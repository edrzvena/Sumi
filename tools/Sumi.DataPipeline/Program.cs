// Builds the hiragana stroke seed from a local KanjiVG checkout.
//
//   dotnet run --project tools/Sumi.DataPipeline -- <kanjivg>/kanji src/Sumi.Infrastructure/Data/Seed/hiragana.json
//
// KanjiVG: https://kanjivg.tagaini.net (CC BY-SA 3.0). Get the files with
//   git clone --depth 1 https://github.com/KanjiVG/kanjivg

using System.Text.Json;
using Sumi.Core.Entities;
using Sumi.Infrastructure.Data.Seed;
using Sumi.Infrastructure.Providers.KanjiVg;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: Sumi.DataPipeline <kanjivg-kanji-dir> <output.json>");
    return 1;
}

var kanjiDir = args[0];
var outputPath = args[1];

// ゐ (U+3090) and ゑ (U+3091) are obsolete and not taught.
int[] obsolete = [0x3090, 0x3091];
var codepoints = Enumerable.Range(0x3041, 0x3093 - 0x3041 + 1).Except(obsolete);

var notesPath = Path.Combine(AppContext.BaseDirectory, "print-differences.json");
var printNotes = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(notesPath))!;

var characters = new List<Character>();
foreach (var codepoint in codepoints)
{
    var file = Path.Combine(kanjiDir, $"{codepoint:x5}.svg");
    await using var stream = File.OpenRead(file);
    var character = KanjiVgReader.Read(stream);

    if (printNotes.TryGetValue(character.Char, out var note))
        character = new Character
        {
            Char = character.Char,
            Codepoint = character.Codepoint,
            Script = character.Script,
            Strokes = character.Strokes,
            PrintDiffers = true,
            PrintNote = note,
        };

    characters.Add(character);
}

var unused = printNotes.Keys.Except(characters.Select(c => c.Char)).ToList();
if (unused.Count > 0)
{
    Console.Error.WriteLine($"Print notes for characters not in the output: {string.Join(", ", unused)}");
    return 1;
}

await using (var output = File.Create(outputPath))
{
    CharacterSeedFile.Write(output, characters, "KanjiVG (https://kanjivg.tagaini.net), CC BY-SA 3.0");
}

Console.WriteLine($"Wrote {characters.Count} characters to {outputPath}");
return 0;
