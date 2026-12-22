using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>Compressed JSON files with the whole dictionary, produced by tools/Sumi.DataPipeline.</summary>
public static class DictionaryFile
{
    /// <summary>Points are stored as whole numbers of this fraction of a unit.</summary>
    private const double Precision = 10;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <param name="Source">Where the data comes from and how old it is.</param>
    /// <param name="Kanji">The most used first.</param>
    /// <param name="Words">The most common first.</param>
    public sealed record Contents(
        string Source, IReadOnlyList<KanjiPart> Parts, IReadOnlyList<DictionaryKanji> Kanji, IReadOnlyList<DictionaryWord> Words);

    public static void Write(Stream output, Contents contents)
    {
        using var zip = new GZipStream(output, CompressionLevel.SmallestSize);
        JsonSerializer.Serialize(zip, contents, Json);
    }

    public static Contents Read(Stream input)
    {
        using var zip = new GZipStream(input, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<Contents>(zip, Json) ?? throw new InvalidDataException("Dictionary file is empty.");
    }

    /// <summary>Writes each stroke as x, y, x, y and so on.</summary>
    public static void WriteStrokes(Stream output, IEnumerable<Character> characters)
    {
        using var zip = new GZipStream(output, CompressionLevel.SmallestSize);
        JsonSerializer.Serialize(zip, characters.ToDictionary(
            c => c.Char,
            c => c.Strokes.Select(s => s.SelectMany(p => new[] { ToInt(p.X), ToInt(p.Y) }))), Json);
    }

    public static IReadOnlyList<Character> ReadStrokes(Stream input)
    {
        using var zip = new GZipStream(input, CompressionMode.Decompress);
        var strokes = JsonSerializer.Deserialize<Dictionary<string, int[][]>>(zip, Json)
            ?? throw new InvalidDataException("Stroke file is empty.");
        return strokes.Select(c => new Character
        {
            Char = c.Key,
            Codepoint = $"{char.ConvertToUtf32(c.Key, 0):x5}",
            Script = Script.Kanji,
            Strokes = c.Value.Select(ToPoints).ToList(),
        }).ToList();
    }

    private static int ToInt(double value) => (int)Math.Round(value * Precision);

    private static IReadOnlyList<StrokePoint> ToPoints(int[] numbers) =>
        numbers.Chunk(2).Select(p => new StrokePoint(p[0] / Precision, p[1] / Precision)).ToArray();
}
