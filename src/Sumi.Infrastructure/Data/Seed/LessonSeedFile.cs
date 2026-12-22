using System.Text.Json;
using System.Text.Json.Serialization;
using Sumi.Core.Entities;
using Sumi.Core.Enums;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>JSON file of lessons; the stage and review status apply to every lesson in the file.</summary>
public static class LessonSeedFile
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static IReadOnlyList<Lesson> Read(Stream input)
    {
        var file = JsonSerializer.Deserialize<SeedFile>(input, Json)
            ?? throw new InvalidDataException("Seed file is empty.");

        return file.Lessons.Select(l => new Lesson
        {
            Slug = l.Slug,
            Title = l.Title,
            Stage = file.Stage,
            Status = file.Status,
            Letters = l.Letters,
            Quiz = l.Quiz,
        }).ToList();
    }

    private sealed record SeedFile(int Stage, ContentStatus Status, List<SeedLesson> Lessons);

    private sealed record SeedLesson(string Slug, string Title, List<Reading> Letters, List<Reading> Quiz);
}
