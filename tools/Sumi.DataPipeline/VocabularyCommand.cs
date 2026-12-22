using System.Xml.Linq;
using Sumi.Core.Entities;
using Sumi.Core.Helpers;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.DataPipeline;

/// <summary>
/// Builds the vocabulary lessons. The levels are Jonathan Waller's estimates (CC BY) with JMdict numbers from
/// https://github.com/stephenmk/yomitan-jlpt-vocab (CC BY-SA 4.0). N5 and N4 come from <c>vocabulary-selection.txt</c>,
/// by topic and translated; the harder levels go from the most to the least common word, with English meanings.
/// Spelling, reading and furigana always come from JMdict and JmdictFurigana.
/// </summary>
public static class VocabularyCommand
{
    private const int WordsPerLesson = 8;
    private const int WordsPerGroup = 40;
    private const int EasiestUntranslated = 3;

    /// <summary>Marks of spellings that are irregular, outdated or rare; "ateji" as in 時計 is normal.</summary>
    private static bool IsNormal(XElement spelling) => spelling.Elements("ke_inf").All(i => i.Value.StartsWith("ateji"));

    public static async Task<int> RunAsync(string datasetsDir, string seedDir)
    {
        var problems = new List<string>();
        var furigana = await Datasets.ReadFuriganaAsync(datasetsDir);
        var selected = VocabularySelection.Read().ToList();
        var listed = Enumerable.Range(JlptLevel.Hardest, EasiestUntranslated)
            .Reverse()
            .SelectMany(level => ReadLevel(datasetsDir, level))
            .DistinctBy(w => w.Id)
            .ToList();
        var needed = selected.Select(w => w.Id).Concat(listed.Select(w => w.Id)).ToHashSet();
        var entries = JmdictReader.ReadEntries(datasetsDir).Where(e => needed.Contains(e.Id())).ToDictionary(e => e.Id());

        var groups = new List<(int Level, string Topic, List<DictionaryWord> Words)>();
        foreach (var topic in selected.GroupBy(w => (w.Level, w.Topic)))
            groups.Add((topic.Key.Level, topic.Key.Topic, topic.Select(ToSelected).OfType<DictionaryWord>().ToList()));
        if (problems.Count > 0)
        {
            problems.ForEach(Console.Error.WriteLine);
            return 1;
        }

        var taught = selected.Select(w => w.Id).ToHashSet();
        foreach (var level in listed.Where(w => !taught.Contains(w.Id)).GroupBy(w => w.Level))
        {
            var words = level.Select(ToCommon).OfType<(int Rank, DictionaryWord Word)>().OrderBy(w => w.Rank).Select(w => w.Word).ToList();
            var first = 1;
            foreach (var group in words.SplitEvenly(WordsPerGroup))
            {
                groups.Add((level.Key, $"Kata {first} sampai {first + group.Count - 1}", group));
                first += group.Count;
            }
        }

        var vocabulary = groups.SelectMany(g => g.Words, (g, word) => (g.Level, Word: word)).ToDictionary(w => w.Word.Id);
        var sentences = SentenceReader.Read(datasetsDir, furigana, vocabulary.Values
            .Select(w => new SentenceReader.KnownWord(w.Level, w.Word, entries[w.Word.Id].Elements("k_ele").Select(k => k.Element("keb")!.Value).ToList()))
            .ToList());

        var lessons = groups
            .GroupBy(g => g.Level)
            .SelectMany(level => level
                .SelectMany(g => g.Words.SplitEvenly(WordsPerLesson), (g, words) => (g.Topic, Words: words))
                .Select((l, i) => new VocabularyLesson(
                    $"n{level.Key}-{i + 1}", level.Key, l.Topic,
                    l.Words.Select(w => new VocabularyWord(w, sentences.GetValueOrDefault(w.Id))).ToList())))
            .ToList();

        await using (var output = File.Create(Path.Combine(seedDir, "vocabulary.json.gz")))
        {
            CompressedJson.Write(output, new VocabularySeedFile(
                "JMdict (EDRDG) and JmdictFurigana, CC BY-SA 4.0; levels by Jonathan Waller, CC BY, through yomitan-jlpt-vocab, CC BY-SA 4.0; sentences from TALPCo, CC BY 4.0; Indonesian word meanings are our own drafts",
                lessons));
        }
        foreach (var level in lessons.GroupBy(l => l.Level))
        {
            var words = level.SelectMany(l => l.Words).ToList();
            Console.WriteLine($"N{level.Key}: {words.Count} words in {level.Count()} lessons, {words.Count(w => w.Example is not null)} with a sentence");
        }
        return 0;

        DictionaryWord? ToSelected(VocabularySelection.SelectedWord word)
        {
            if (!entries.TryGetValue(word.Id, out var entry))
            {
                problems.Add($"{word.Written} has number {word.Id}, which JMdict does not have");
                return null;
            }
            var isKana = word.Written == word.Reading && entry.Elements("r_ele").Any(r => r.Element("reb")!.Value == word.Reading);
            if (isKana || entry.Spellings().Any(s => (s.Written, s.Reading) == (word.Written, word.Reading)))
                return new DictionaryWord(word.Id, word.Written, word.Reading, word.Meaning, entry.Meanings(), Split(word.Written, word.Reading));
            problems.Add($"{word.Written} ({word.Reading}) is not in JMdict entry {word.Id}");
            return null;
        }

        // Leaves out words that JMdict does not call common; the lists contain some oddities.
        (int, DictionaryWord)? ToCommon(ListedWord word)
        {
            if (!entries.TryGetValue(word.Id, out var entry) || entry.Elements("r_ele").FirstOrDefault(r => r.Element("reb")!.Value == word.Kana) is not { } sound)
                return null;
            var rank = JmdictReader.Rank(entry.Elements("k_ele").Elements("ke_pri").Concat(sound.Elements("re_pri")));
            if (rank == int.MaxValue)
                return null;
            var spellings = entry.Spellings()
                .Where(s => s.Reading == word.Kana && IsNormal(s.Spelling) && furigana.ContainsKey((s.Written, s.Reading)))
                .Select(s => s.Written)
                .ToList();
            var usuallyKana = entry.Elements("sense").First().Elements("misc").Any(m => m.Value.Contains("kana alone"));
            var written = usuallyKana || word.Written == "" ? word.Kana : spellings.Contains(word.Written) ? word.Written : spellings.FirstOrDefault() ?? word.Kana;
            return (rank, new DictionaryWord(word.Id, written, word.Kana, null, entry.Meanings(), Split(written, word.Kana)));
        }

        // A word that JmdictFurigana cannot split is read as a whole.
        IReadOnlyList<FuriganaPart> Split(string written, string reading) =>
            written == reading ? [new FuriganaPart(written, null)] : furigana.GetValueOrDefault((written, reading)) ?? [new FuriganaPart(written, reading)];
    }

    private static IEnumerable<ListedWord> ReadLevel(string dir, int level) =>
        File.ReadLines(Path.Combine(dir, "levels", $"n{level}.csv")).Skip(1)
            .Select(l => l.Split(','))
            .Where(f => f.Length >= 4 && f[0].Length > 0)
            .Select(f => new ListedWord(level, f[0], f[1], f[2]));

    private sealed record ListedWord(int Level, string Id, string Kana, string Written);
}
