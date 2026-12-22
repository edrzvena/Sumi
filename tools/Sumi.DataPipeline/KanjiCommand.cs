using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Helpers;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.DataPipeline;

/// <summary>
/// Builds the kanji lessons per JLPT level from the dictionary, which has to be built first. The kanji in
/// <c>kanji-selection.txt</c> come first in their level, with hand-picked words; the others follow by how often they
/// are used, with common words from the dictionary. That file only selects and translates: anything the datasets do
/// not contain stops the build.
/// </summary>
public static class KanjiCommand
{
    private const int Stage = 4;
    private const int KanjiPerLesson = 5;
    private const int WordsPerKanji = 2;

    public static async Task<int> RunAsync(string kanjiDir, string datasetsDir, string seedDir)
    {
        var problems = new List<string>();
        var wordIds = await ReadWordIdsAsync(datasetsDir);
        var furigana = await Datasets.ReadFuriganaAsync(datasetsDir);
        var selected = KanjiSelection.Read().SelectMany(l => l).ToList();
        DictionaryFile.Contents dictionary;
        await using (var input = File.OpenRead(Path.Combine(seedDir, "dictionary.json.gz")))
            dictionary = DictionaryFile.Read(input);
        var known = dictionary.Kanji.ToDictionary(k => k.Char);

        var characters = selected.Select(k => ReadStrokes(kanjiDir, k.Char)).ToList();
        problems.AddRange(characters
            .Where(c => c.StrokeCount != known[c.Char].StrokeCount)
            .Select(c => $"{c.Char} has {c.StrokeCount} strokes in KanjiVG and {known[c.Char].StrokeCount} in KANJIDIC2"));
        problems.AddRange(selected.Where(k => known[k.Char].Level is null).Select(k => $"{k.Char} has no level"));

        var picked = selected.ToDictionary(k => k.Char, k => k.Words.Select(w => ToWord(k.Char, w)).OfType<DictionaryWord>().ToList());
        var used = picked.Values.SelectMany(w => w).Select(w => w.Written).ToHashSet();
        var candidates = CommonWords(dictionary);
        var lessons = new List<KanjiSeedFile.KanjiLesson>();
        for (var level = JlptLevel.Easiest; level >= JlptLevel.Hardest; level--)
        {
            var kanji = selected.Select(k => known[k.Char])
                .Concat(dictionary.Kanji.Where(k => !picked.ContainsKey(k.Char)))
                .Where(k => k.Level == level)
                .ToList();
            foreach (var group in kanji.SplitEvenly(KanjiPerLesson))
            {
                var inLesson = new HashSet<string>();
                lessons.Add(new KanjiSeedFile.KanjiLesson(level, group.Select(k => new Kanji
                {
                    Char = k.Char,
                    Meaning = k.Meaning ?? throw new InvalidDataException($"{k.Char} has no Indonesian meaning."),
                    Words = picked.GetValueOrDefault(k.Char) ?? PickWords(k.Char, inLesson),
                }).ToList()));
            }
        }

        problems.AddRange(lessons
            .SelectMany(l => l.Kanji.GroupBy(k => k.Meaning).Where(g => g.Count() > 1))
            .Select(g => $"{string.Join(" ", g.Select(k => k.Char))} are in one lesson and all mean {g.Key}"));
        if (problems.Count > 0)
        {
            problems.ForEach(Console.Error.WriteLine);
            return 1;
        }

        await using (var output = File.Create(Path.Combine(seedDir, "kanji-strokes.json")))
            CharacterSeedFile.Write(output, characters, "KanjiVG (https://kanjivg.tagaini.net), CC BY-SA 3.0");
        await using (var output = File.Create(Path.Combine(seedDir, "kanji.json.gz")))
        {
            CompressedJson.Write(output, new KanjiSeedFile(
                "KANJIDIC2, JMdict (EDRDG) and JmdictFurigana, CC BY-SA 4.0; levels from Jonathan Waller's lists, CC BY; Indonesian meanings are our own drafts",
                Stage, ContentStatus.Draft, lessons));
        }
        foreach (var level in lessons.GroupBy(l => l.Level))
        {
            var kanji = level.SelectMany(l => l.Kanji).ToList();
            Console.WriteLine($"N{level.Key}: {kanji.Count} kanji in {level.Count()} lessons, {kanji.Count(k => k.Words.Count == 0)} without words");
        }
        return 0;

        // New words where possible; a kanji such as 貿 only has 貿易, which 易 may have shown before.
        List<DictionaryWord> PickWords(string kanji, HashSet<string> inLesson)
        {
            var words = candidates[kanji].Where(w => !used.Contains(w.Written)).DistinctBy(w => w.Written).Take(WordsPerKanji).ToList();
            if (words.Count == 0)
                words = candidates[kanji].Where(w => !inLesson.Contains(w.Written)).Take(1).ToList();
            used.UnionWith(words.Select(w => w.Written));
            inLesson.UnionWith(words.Select(w => w.Written));
            return words;
        }

        DictionaryWord? ToWord(string kanji, KanjiSelection.SelectedWord word)
        {
            var key = (word.Written, word.Reading);
            if (word.Written.Contains(kanji) && wordIds.TryGetValue(key, out var id) && furigana.TryGetValue(key, out var parts))
                return new DictionaryWord(id, word.Written, word.Reading, word.Meaning, [], parts);
            problems.Add($"{word.Written} ({word.Reading}) does not contain {kanji}, or is missing from JMdict or JmdictFurigana");
            return null;
        }
    }

    /// <summary>The words of each kanji: translated beginner words first, then the most common.</summary>
    private static ILookup<string, DictionaryWord> CommonWords(DictionaryFile.Contents dictionary) => dictionary.Words
        .OrderBy(w => w.Meaning is null)
        .SelectMany(w => w.Written.EnumerateRunes().Select(r => r.ToString()).Distinct(), (w, c) => (Char: c, Word: w))
        .ToLookup(p => p.Char, p => p.Word);

    private static async Task<Dictionary<(string, string), string>> ReadWordIdsAsync(string dir)
    {
        using var file = await Datasets.OpenAsync(dir, "jmdict-eng-common-*.json");
        var ids = new Dictionary<(string, string), string>();
        foreach (var word in file.RootElement.GetProperty("words").EnumerateArray())
        {
            foreach (var kana in word.GetProperty("kana").EnumerateArray())
            {
                var appliesTo = kana.GetProperty("appliesToKanji").EnumerateArray().Select(k => k.GetString()).ToList();
                foreach (var written in word.GetProperty("kanji").EnumerateArray().Select(k => k.GetProperty("text").GetString()!))
                {
                    if (appliesTo.Contains("*") || appliesTo.Contains(written))
                        ids.TryAdd((written, kana.GetProperty("text").GetString()!), word.GetProperty("id").GetString()!);
                }
            }
        }
        return ids;
    }

    private static Character ReadStrokes(string kanjiDir, string character)
    {
        using var stream = File.OpenRead(Path.Combine(kanjiDir, $"{char.ConvertToUtf32(character, 0):x5}.svg"));
        return KanjiVgReader.Read(stream);
    }
}
