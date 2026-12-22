using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Infrastructure.Data.Seed;

namespace Sumi.Infrastructure.Repositories;

/// <summary>Serves characters straight from the embedded data files. Register as a singleton.</summary>
public sealed class SeedCharacterRepository : ICharacterRepository
{
    private readonly Dictionary<string, Character> _taught = SeedData.Characters().ToDictionary(c => c.Char);

    /// <summary>Only read when someone looks beyond the lessons, because there are thousands.</summary>
    private readonly Lazy<Dictionary<string, Character>> _all;

    public SeedCharacterRepository() => _all = new(() =>
        _taught.Values.Concat(SeedData.DictionaryStrokes().Where(c => !_taught.ContainsKey(c.Char))).ToDictionary(c => c.Char));

    public IReadOnlyCollection<Character> GetAll() => _all.Value.Values;

    public Character? Find(string character) =>
        _taught.GetValueOrDefault(character) ?? _all.Value.GetValueOrDefault(character);
}
