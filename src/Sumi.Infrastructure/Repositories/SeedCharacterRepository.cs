using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Serves characters straight from the embedded seed files. Register as a singleton.</summary>
public sealed class SeedCharacterRepository : ICharacterRepository
{
    private readonly Dictionary<string, Character> _characters = SeedData.Characters().ToDictionary(c => c.Char);

    public Character? Find(string character) => _characters.GetValueOrDefault(character);
}
