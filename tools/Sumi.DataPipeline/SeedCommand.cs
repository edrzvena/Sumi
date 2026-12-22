using System.Text.Json;
using Sumi.Core.Entities;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Providers.KanjiVg;

namespace Sumi.DataPipeline;

/// <summary>
/// Builds the kana stroke seeds from a local KanjiVG checkout.
/// KanjiVG: https://kanjivg.tagaini.net (CC BY-SA 3.0). Get the files with
/// <c>git clone --depth 1 https://github.com/KanjiVG/kanjivg</c>.
/// </summary>
public static class SeedCommand
{
    public static async Task<int> RunAsync(string kanjiDir, string seedDir)
    {
        // ゐ and ゑ are obsolete and not taught. Every katakana sits this far above its hiragana.
        const int katakanaOffset = 'ア' - 'あ';
        var hiragana = Enumerable.Range('ぁ', 'ん' - 'ぁ' + 1).Except(['ゐ', 'ゑ']).ToList();
        var files = new Dictionary<string, IEnumerable<int>>
        {
            ["hiragana.json"] = hiragana,
            ["katakana.json"] = hiragana.Select(c => c + katakanaOffset),
        };

        var notesPath = Path.Combine(AppContext.BaseDirectory, "print-differences.json");
        var printNotes = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(notesPath))!;

        foreach (var (fileName, codepoints) in files)
        {
            var characters = codepoints.Select(c => Read(kanjiDir, c, printNotes)).ToList();
            await using var output = File.Create(Path.Combine(seedDir, fileName));
            CharacterSeedFile.Write(output, characters, "KanjiVG (https://kanjivg.tagaini.net), CC BY-SA 3.0");
            Console.WriteLine($"Wrote {characters.Count} characters to {output.Name}");
        }

        if (printNotes.Count > 0)
        {
            Console.Error.WriteLine($"Print notes for characters not in the output: {string.Join(", ", printNotes.Keys)}");
            return 1;
        }
        return 0;
    }

    /// <summary>Reads one character and takes its print note, if any, out of the notes.</summary>
    private static Character Read(string kanjiDir, int codepoint, Dictionary<string, string> printNotes)
    {
        using var stream = File.OpenRead(Path.Combine(kanjiDir, $"{codepoint:x5}.svg"));
        var character = KanjiVgReader.Read(stream);
        return !printNotes.Remove(character.Char, out var note)
            ? character
            : new Character
            {
                Char = character.Char,
                Codepoint = character.Codepoint,
                Script = character.Script,
                Strokes = character.Strokes,
                PrintDiffers = true,
                PrintNote = note,
            };
    }
}
