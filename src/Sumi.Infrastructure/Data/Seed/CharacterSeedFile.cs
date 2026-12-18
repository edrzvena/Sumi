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
        // Keep kana readable in the file instead of \u escapes.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static void Write(Stream output, IEnumerable<Character> characters, string source)
    {
        using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true, Encoder = Json.Encoder });
        writer.WriteStartObject();
        writer.WriteString("source", source);
        writer.WriteStartArray("characters");
        foreach (var c in characters)
        {
            writer.WriteStartObject();
            writer.WriteString("char", c.Char);
            writer.WriteString("codepoint", c.Codepoint);
            writer.WriteString("script", JsonNamingPolicy.CamelCase.ConvertName(c.Script.ToString()));
            writer.WriteBoolean("printDiffers", c.PrintDiffers);
            writer.WriteString("printNote", c.PrintNote);
            WriteStrokes(writer, c.Strokes);
            writer.WriteStartArray("variants");
            foreach (var v in c.Variants)
            {
                writer.WriteStartObject();
                writer.WriteNumber("variantId", v.VariantId);
                writer.WriteString("note", v.Note);
                WriteStrokes(writer, v.Strokes);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>One stroke per line keeps the file small and its diffs readable.</summary>
    private static void WriteStrokes(Utf8JsonWriter writer, IReadOnlyList<IReadOnlyList<StrokePoint>> strokes)
    {
        writer.WriteStartArray("strokes");
        foreach (var stroke in strokes)
        {
            var points = stroke.Select(p => FormattableString.Invariant($"[{Math.Round(p.X, 2)},{Math.Round(p.Y, 2)}]"));
            writer.WriteRawValue($"[{string.Join(",", points)}]");
        }
        writer.WriteEndArray();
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
