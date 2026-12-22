using System.Text.Json;
using Sumi.Core.Entities;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.DataPipeline;

/// <summary>
/// Builds the kanji dictionary from KANJIDIC2, JMdict, RADKFILE and KRADFILE (https://www.edrdg.org, CC BY-SA 4.0),
/// JmdictFurigana (CC BY-SA), the JLPT levels of kanji-data (MIT) and KanjiVG (CC BY-SA 3.0). The EDRDG licence asks for an update every month.
/// </summary>
public static class DictionaryCommand
{
    private const double StrokeTolerance = 0.15; // too small to see on a 109 wide board

    /// <summary>What RADKFILE writes with a kanji because its own character set lacked the real part.</summary>
    private static readonly Dictionary<string, string> RealParts = new()
    {
        ["化"] = "亻", ["个"] = "𠆢", ["并"] = "丷", ["刈"] = "刂", ["乞"] = "𠂉", ["込"] = "⻌", ["尚"] = "⺌",
        ["忙"] = "忄", ["扎"] = "扌", ["汁"] = "氵", ["犯"] = "犭", ["艾"] = "艹", ["邦"] = "⻏", ["阡"] = "⻖",
        ["老"] = "耂", ["杰"] = "灬", ["礼"] = "礻", ["疔"] = "疒", ["禹"] = "禸", ["初"] = "衤", ["買"] = "罒",
        ["滴"] = "啇",
    };

    public static async Task<int> RunAsync(string kanjiDir, string datasetsDir, string seedDir)
    {
        var selected = KanjiSelection.Read().SelectMany(l => l).ToList();
        var kanjiMeanings = ReadMeanings();
        foreach (var kanji in selected)
            kanjiMeanings[kanji.Char] = kanji.Meaning;
        // Where both files translate a word, the one picked for its kanji wins.
        var wordMeanings = selected.SelectMany(k => k.Words).Select(w => (Key: (w.Written, w.Reading), w.Meaning))
            .Concat(VocabularySelection.Read().Select(w => (Key: (w.Written, w.Reading), w.Meaning)))
            .DistinctBy(w => w.Key)
            .ToDictionary(w => w.Key, w => w.Meaning);

        var parts = await ReadPartsAsync(datasetsDir);
        var kanjiList = await ReadKanjiAsync(datasetsDir, kanjiMeanings, await Datasets.ReadKanjiLevelsAsync(datasetsDir));
        var words = ReadWords(datasetsDir, await Datasets.ReadFuriganaAsync(datasetsDir), wordMeanings);

        var unknown = kanjiMeanings.Keys.Except(kanjiList.Select(k => k.Char)).ToList();
        if (unknown.Count > 0)
        {
            Console.Error.WriteLine($"Meanings for kanji that are not in KANJIDIC2: {string.Join(" ", unknown)}");
            return 1;
        }

        await using (var output = File.Create(Path.Combine(seedDir, "dictionary.json.gz")))
        {
            var source = $"KANJIDIC2, JMdict, RADKFILE, KRADFILE (EDRDG) and JmdictFurigana, CC BY-SA 4.0, built {DateTime.UtcNow:yyyy-MM-dd}";
            DictionaryFile.Write(output, new DictionaryFile.Contents(source, parts, kanjiList, words));
        }

        var characters = kanjiList.Select(k => ReadStrokes(kanjiDir, k.Char)).OfType<Character>().ToList();
        await using (var output = File.Create(Path.Combine(seedDir, "dictionary-strokes.json.gz")))
            DictionaryFile.WriteStrokes(output, characters);

        Console.WriteLine($"Wrote {kanjiList.Count} kanji ({kanjiMeanings.Count} translated, {characters.Count} with strokes), {words.Count} words and {parts.Count} parts");
        return 0;
    }

    private static Dictionary<string, string> ReadMeanings() =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "kanji-meanings.txt"))
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Select(l => l.Split(' ', 2))
            .ToDictionary(l => l[0], l => l[1].Trim());

    private static async Task<List<KanjiPart>> ReadPartsAsync(string dir)
    {
        using var file = await Datasets.OpenAsync(dir, "radkfile-*.json");
        return file.RootElement.GetProperty("radicals").EnumerateObject()
            .Select(r => new KanjiPart(r.Name, RealParts.GetValueOrDefault(r.Name, r.Name), r.Value.GetProperty("strokeCount").GetInt32()))
            .OrderBy(p => p.StrokeCount)
            .ToList();
    }

    private static async Task<List<DictionaryKanji>> ReadKanjiAsync(
        string dir, Dictionary<string, string> meanings, Dictionary<string, int> levels)
    {
        using var partsFile = await Datasets.OpenAsync(dir, "kradfile-*.json");
        var parts = partsFile.RootElement.GetProperty("kanji");
        using var file = await Datasets.OpenAsync(dir, "kanjidic2-all-*.json");
        return file.RootElement.GetProperty("characters").EnumerateArray()
            .Select(c =>
            {
                var literal = c.GetProperty("literal").GetString()!;
                var misc = c.GetProperty("misc");
                var groups = c.GetProperty("readingMeaning") is { ValueKind: JsonValueKind.Object } readingMeaning
                    ? readingMeaning.GetProperty("groups").EnumerateArray().ToList()
                    : [];
                List<string> Values(string list, string key, string value) => groups
                    .SelectMany(g => g.GetProperty(list).EnumerateArray())
                    .Where(v => v.GetProperty(key).GetString() == value)
                    .Select(v => v.GetProperty("value").GetString()!)
                    .ToList();
                return new DictionaryKanji(
                    literal,
                    meanings.GetValueOrDefault(literal),
                    Values("meanings", "lang", "en").Take(JmdictReader.MaxMeanings).ToList(),
                    Values("readings", "type", "ja_on"),
                    Values("readings", "type", "ja_kun"),
                    misc.GetProperty("strokeCounts")[0].GetInt32(),
                    Number(misc, "grade"),
                    Number(misc, "frequency"),
                    // Level 4 and 3 before 2010 became N5 and N4.
                    levels.TryGetValue(literal, out var level) ? level : Number(misc, "jlptLevel") is { } old and >= 3 ? old + 1 : null,
                    parts.TryGetProperty(literal, out var own) ? own.EnumerateArray().Select(p => p.GetString()!).ToList() : []);
            })
            .OrderBy(k => k.Frequency ?? int.MaxValue)
            .ThenBy(k => k.Grade ?? int.MaxValue)
            .ThenBy(k => k.StrokeCount)
            .ToList();
    }

    private static int? Number(JsonElement parent, string name) =>
        parent.GetProperty(name) is { ValueKind: JsonValueKind.Number } number ? number.GetInt32() : null;

    /// <summary>Takes one spelling and reading from every common word that is written with kanji.</summary>
    private static List<DictionaryWord> ReadWords(
        string dir,
        Dictionary<(string, string), IReadOnlyList<FuriganaPart>> furigana,
        Dictionary<(string, string), string> meanings)
    {
        var words = new List<(int Rank, DictionaryWord Word)>();
        foreach (var entry in JmdictReader.ReadEntries(dir))
        {
            var candidates =
                from s in entry.Spellings()
                let key = (s.Written, s.Reading)
                where furigana.ContainsKey(key)
                let rank = Math.Max(JmdictReader.Rank(s.Spelling.Elements("ke_pri")), JmdictReader.Rank(s.Sound.Elements("re_pri")))
                where rank < int.MaxValue
                orderby meanings.ContainsKey(key) ? 0 : 1, rank
                select (rank, key);
            if (candidates.FirstOrDefault() is not { key.Written: not null } best)
                continue;

            words.Add((best.rank, new DictionaryWord(
                entry.Id(), best.key.Written, best.key.Reading, meanings.GetValueOrDefault(best.key), entry.Meanings(), furigana[best.key])));
        }
        return words.OrderBy(w => w.Rank).Select(w => w.Word).ToList();
    }

    private static Character? ReadStrokes(string kanjiDir, string kanji)
    {
        var path = Path.Combine(kanjiDir, $"{char.ConvertToUtf32(kanji, 0):x5}.svg");
        if (!File.Exists(path))
            return null;
        using var stream = File.OpenRead(path);
        try
        {
            var character = KanjiVgReader.Read(stream);
            return new Character
            {
                Char = character.Char,
                Codepoint = character.Codepoint,
                Script = character.Script,
                Strokes = character.Strokes.Select(Simplify).ToList(),
            };
        }
        catch (InvalidDataException e)
        {
            Console.Error.WriteLine($"Left out the strokes of {kanji}: {e.Message}");
            return null;
        }
    }

    /// <summary>Drops points that lie on the line between their neighbours (Ramer, Douglas and Peucker).</summary>
    private static IReadOnlyList<StrokePoint> Simplify(IReadOnlyList<StrokePoint> points)
    {
        if (points.Count < 3)
            return points;
        var (first, last) = (points[0], points[^1]);
        var (farthest, distance) = (0, 0d);
        for (var i = 1; i < points.Count - 1; i++)
        {
            var d = DistanceToSegment(points[i], first, last);
            if (d > distance)
                (farthest, distance) = (i, d);
        }
        return distance <= StrokeTolerance
            ? [first, last]
            : [.. Simplify(points.Take(farthest + 1).ToList()).SkipLast(1), .. Simplify(points.Skip(farthest).ToList())];
    }

    private static double DistanceToSegment(StrokePoint p, StrokePoint a, StrokePoint b)
    {
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        var lengthSquared = dx * dx + dy * dy;
        var t = lengthSquared == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared, 0, 1);
        return Math.Sqrt(Math.Pow(p.X - a.X - t * dx, 2) + Math.Pow(p.Y - a.Y - t * dy, 2));
    }
}
