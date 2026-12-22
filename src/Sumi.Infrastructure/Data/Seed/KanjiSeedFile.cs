using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>JSON file of the taught kanji, grouped into lessons, produced from JMdict and JmdictFurigana.</summary>
public static class KanjiSeedFile
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Keeps the words of a kanji on one line, so the file stays short.</summary>
    public static void Write(Stream output, int stage, string source, IEnumerable<IReadOnlyList<Kanji>> lessons)
    {
        using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true, Encoder = Json.Encoder });
        writer.WriteStartObject();
        writer.WriteString("source", source);
        writer.WriteNumber("stage", stage);
        writer.WriteString("status", "draft");
        writer.WriteStartArray("lessons");
        foreach (var lesson in lessons)
        {
            writer.WriteStartArray();
            foreach (var kanji in lesson)
            {
                writer.WriteStartObject();
                writer.WriteString("char", kanji.Char);
                writer.WriteString("meaning", kanji.Meaning);
                writer.WriteStartArray("words");
                foreach (var word in kanji.Words)
                    writer.WriteRawValue(JsonSerializer.Serialize(word, Json));
                writer.WriteEndArray();
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    public static IReadOnlyList<Kanji> ReadKanji(Stream input) => Read(input).Lessons.SelectMany(l => l).ToList();

    public static IReadOnlyList<Lesson> ReadLessons(Stream input)
    {
        var file = Read(input);
        return file.Lessons.Select((kanji, i) =>
        {
            var letters = kanji.Select(k => new Reading(k.Char, k.Meaning, ReadingKind.Meaning)).ToList();
            var words = kanji.SelectMany(k => k.Words).Select(w => new Reading(w.Written, w.Reading, ReadingKind.Word, w.Meaning));
            return new Lesson
            {
                Slug = $"kanji-{i + 1}",
                Stage = file.Stage,
                Status = file.Status,
                Letters = letters,
                Quiz = [.. letters, .. words],
            };
        }).ToList();
    }

    private static SeedFile Read(Stream input) =>
        JsonSerializer.Deserialize<SeedFile>(input, Json) ?? throw new InvalidDataException("Seed file is empty.");

    private sealed record SeedFile(int Stage, ContentStatus Status, List<List<Kanji>> Lessons);
}
