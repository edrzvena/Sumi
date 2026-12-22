using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>JSON in a gzip file, for the seed files that are too large to read by eye.</summary>
public static class CompressedJson
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static void Write<T>(Stream output, T value)
    {
        using var zip = new GZipStream(output, CompressionLevel.SmallestSize);
        JsonSerializer.Serialize(zip, value, Json);
    }

    public static T Read<T>(Stream input)
    {
        using var zip = new GZipStream(input, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<T>(zip, Json) ?? throw new InvalidDataException("Seed file is empty.");
    }
}
