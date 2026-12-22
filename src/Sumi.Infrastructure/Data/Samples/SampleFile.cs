using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Samples;

/// <summary>Handwriting samples in a file, one JSON object per line so changes are easy to review.</summary>
public static class SampleFile
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Write(Stream stream, IEnumerable<StrokeSample> samples)
    {
        using var writer = new StreamWriter(stream, leaveOpen: true) { NewLine = "\n" };
        foreach (var sample in samples)
            writer.WriteLine(JsonSerializer.Serialize(sample, Json));
    }

    public static IReadOnlyList<StrokeSample> Read(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var samples = new List<StrokeSample>();
        while (reader.ReadLine() is { } line)
            samples.Add(JsonSerializer.Deserialize<StrokeSample>(line, Json)!);
        return samples;
    }
}
