using Sumi.Core.Entities;
using Sumi.Core.Interfaces.Repositories;

namespace Sumi.Tests.Fakes;

public sealed class FakeCharacterRepository(params Character[] characters) : ICharacterRepository
{
    public IReadOnlyCollection<Character> GetAll() => characters;

    public Character? Find(string character) => characters.SingleOrDefault(c => c.Char == character);
}
