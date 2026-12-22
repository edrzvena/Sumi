using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>Seed files embedded in this assembly (regenerate the stroke data with tools/Sumi.DataPipeline).</summary>
public static class SeedData
{
    public static IReadOnlyList<Character> Hiragana() => Load("hiragana.json", CharacterSeedFile.Read);

    public static IReadOnlyList<Lesson> HiraganaLessons() => Load("hiragana-lessons.json", LessonSeedFile.Read);

    private static IReadOnlyList<T> Load<T>(string fileName, Func<Stream, IReadOnlyList<T>> read)
    {
        var name = $"Sumi.Seed.{fileName}";
        using var stream = typeof(SeedData).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded seed '{name}' not found.");
        return read(stream);
    }
}
