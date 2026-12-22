using System.Text.Json;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>Seed files embedded in this assembly (regenerate the stroke data with tools/Sumi.DataPipeline).</summary>
public static class SeedData
{
    public static IReadOnlyList<Character> Characters() =>
        [.. Load("hiragana.json", CharacterSeedFile.Read), .. Load("katakana.json", CharacterSeedFile.Read), .. Load("kanji-strokes.json", CharacterSeedFile.Read)];

    public static IReadOnlyList<Lesson> Lessons() =>
        [.. Load("hiragana-lessons.json", LessonSeedFile.Read), .. Load("katakana-lessons.json", LessonSeedFile.Read), .. Load("kanji.json", KanjiSeedFile.ReadLessons)];

    public static IReadOnlyList<Kanji> Kanji() => Load("kanji.json", KanjiSeedFile.ReadKanji);

    public static IReadOnlyList<Stage> Stages() =>
        Load("stages.json", stream => JsonSerializer.Deserialize<List<Stage>>(stream, JsonSerializerOptions.Web)!);

    private static IReadOnlyList<T> Load<T>(string fileName, Func<Stream, IReadOnlyList<T>> read)
    {
        var name = $"Sumi.Seed.{fileName}";
        using var stream = typeof(SeedData).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded seed '{name}' not found.");
        return read(stream);
    }
}
