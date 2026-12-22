using System.Text.Json;
using Sumi.Core.Entities;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.DataPipeline;

/// <summary>
/// Builds the kanji lessons from <c>kanji-selection.txt</c>. That file only selects and translates: every word,
/// reading and furigana comes from the datasets, and anything they do not contain stops the build.
/// <list type="bullet">
/// <item>KANJIDIC2 and JMdict as JSON: https://github.com/scriptin/jmdict-simplified (CC BY-SA 4.0)</item>
/// <item>JmdictFurigana: https://github.com/Doublevil/JmdictFurigana (CC BY-SA)</item>
/// <item>KanjiVG: https://kanjivg.tagaini.net (CC BY-SA 3.0)</item>
/// </list>
/// </summary>
public static class KanjiCommand
{
    private const int Stage = 4;
    private const int BeginnerLevel = 4; // KANJIDIC2 only has the four levels from before 2010; 4 is the easiest

    public static async Task<int> RunAsync(string kanjiDir, string datasetsDir, string seedDir)
    {
        var problems = new List<string>();
        var strokeCounts = await ReadBeginnerKanjiAsync(datasetsDir);
        var wordIds = await ReadWordIdsAsync(datasetsDir);
        var furigana = await Datasets.ReadFuriganaAsync(datasetsDir);

        var lessons = KanjiSelection.Read().Select(lesson => lesson.Select(entry => new Kanji
        {
            Char = entry.Char,
            Meaning = entry.Meaning,
            Words = entry.Words.Select(w => ToWord(entry.Char, w)).OfType<Word>().ToList(),
        }).ToList()).ToList();

        var taught = lessons.SelectMany(l => l).Select(k => k.Char).ToList();
        problems.AddRange(strokeCounts.Keys.Except(taught).Select(c => $"{c} is not in the selection"));
        problems.AddRange(taught.Except(strokeCounts.Keys).Select(c => $"{c} is not a beginner kanji"));

        var characters = taught.Select(c => ReadStrokes(kanjiDir, c)).ToList();
        problems.AddRange(characters
            .Where(c => strokeCounts.TryGetValue(c.Char, out var counts) && !counts.Contains(c.StrokeCount))
            .Select(c => $"{c.Char} has {c.StrokeCount} strokes in KanjiVG, which KANJIDIC2 does not list"));

        if (problems.Count > 0)
        {
            problems.ForEach(Console.Error.WriteLine);
            return 1;
        }

        await using (var output = File.Create(Path.Combine(seedDir, "kanji-strokes.json")))
            CharacterSeedFile.Write(output, characters, "KanjiVG (https://kanjivg.tagaini.net), CC BY-SA 3.0");
        await using (var output = File.Create(Path.Combine(seedDir, "kanji.json")))
            KanjiSeedFile.Write(output, Stage, "JMdict (EDRDG) and JmdictFurigana, CC BY-SA 4.0; Indonesian meanings are our own drafts", lessons);
        Console.WriteLine($"Wrote {taught.Count} kanji and {lessons.Sum(l => l.Sum(k => k.Words.Count))} words to {seedDir}");
        return 0;

        Word? ToWord(string kanji, KanjiSelection.SelectedWord word)
        {
            var key = (word.Written, word.Reading);
            if (word.Written.Contains(kanji) && wordIds.TryGetValue(key, out var id) && furigana.TryGetValue(key, out var parts))
                return new Word(id, word.Written, word.Reading, word.Meaning, parts);
            problems.Add($"{word.Written} ({word.Reading}) does not contain {kanji}, or is missing from JMdict or JmdictFurigana");
            return null;
        }
    }

    /// <summary>Stroke counts of the beginner kanji.</summary>
    private static async Task<Dictionary<string, int[]>> ReadBeginnerKanjiAsync(string dir)
    {
        using var file = await Datasets.OpenAsync(dir, "kanjidic2-en-*.json");
        return file.RootElement.GetProperty("characters").EnumerateArray()
            .Select(c => (Char: c.GetProperty("literal").GetString()!, Misc: c.GetProperty("misc")))
            .Where(c => c.Misc.GetProperty("jlptLevel") is { ValueKind: JsonValueKind.Number } level && level.GetInt32() == BeginnerLevel)
            .ToDictionary(c => c.Char, c => c.Misc.GetProperty("strokeCounts").EnumerateArray().Select(n => n.GetInt32()).ToArray());
    }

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
