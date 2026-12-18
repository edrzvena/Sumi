using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Seed;

/// <summary>Seed files embedded in this assembly (regenerate them with tools/Sumi.DataPipeline).</summary>
public static class SeedData
{
    public static IReadOnlyList<Character> Hiragana() => Load("hiragana.json");

    private static IReadOnlyList<Character> Load(string fileName)
    {
        var name = $"Sumi.Seed.{fileName}";
        using var stream = typeof(SeedData).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded seed '{name}' not found.");
        return CharacterSeedFile.Read(stream);
    }
}
