using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Serves the taught kanji straight from the embedded seed file. Register as a singleton.</summary>
public sealed class SeedKanjiRepository : IKanjiRepository
{
    private readonly Dictionary<string, Kanji> _kanji = SeedData.Kanji().ToDictionary(k => k.Char);

    public Kanji? Find(string character) => _kanji.GetValueOrDefault(character);
}
