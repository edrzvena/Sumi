using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>JSON file of characters with reference strokes, produced from KanjiVG.</summary>
public static class CharacterSeedFile
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Keep kana readable in the file instead of \u escapes.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static void Write(Stream output, IEnumerable<Character> characters, string source)
    {
        var file = new SeedFile(source, characters.Select(c => new SeedCharacter(
            c.Char,
            c.Codepoint,
            c.Script,
            c.PrintDiffers,
            c.PrintNote,
            ToArrays(c.Strokes),
            c.Variants.Select(v => new SeedVariant(v.VariantId, v.Note, ToArrays(v.Strokes))).ToList())).ToList());

        JsonSerializer.Serialize(output, file, Json);
    }

    public static IReadOnlyList<Character> Read(Stream input)
    {
        var file = JsonSerializer.Deserialize<SeedFile>(input, Json)
            ?? throw new InvalidDataException("Seed file is empty.");

        return file.Characters.Select(c => new Character
        {
            Char = c.Char,
            Codepoint = c.Codepoint,
            Script = c.Script,
            PrintDiffers = c.PrintDiffers,
            PrintNote = c.PrintNote,
            Strokes = ToPoints(c.Strokes),
            Variants = (c.Variants ?? []).Select(v => new StrokeVariant
            {
                VariantId = v.VariantId,
                Note = v.Note,
                Strokes = ToPoints(v.Strokes),
            }).ToList(),
        }).ToList();
    }

    private static double[][][] ToArrays(IReadOnlyList<IReadOnlyList<StrokePoint>> strokes) =>
        strokes.Select(stroke => stroke.Select(p => new[] { Math.Round(p.X, 2), Math.Round(p.Y, 2) }).ToArray()).ToArray();

    private static IReadOnlyList<IReadOnlyList<StrokePoint>> ToPoints(double[][][] strokes) =>
        strokes.Select(stroke => (IReadOnlyList<StrokePoint>)stroke.Select(p => new StrokePoint(p[0], p[1])).ToArray()).ToList();

    private sealed record SeedFile(string Source, List<SeedCharacter> Characters);

    private sealed record SeedCharacter(
        string Char,
        string Codepoint,
        Script Script,
        bool PrintDiffers,
        string? PrintNote,
        double[][][] Strokes,
        List<SeedVariant>? Variants);

    private sealed record SeedVariant(int VariantId, string? Note, double[][][] Strokes);
}
