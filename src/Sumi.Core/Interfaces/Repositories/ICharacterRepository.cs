using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface ICharacterRepository
{
    /// <summary>Everything that can be written, including kanji that no lesson teaches.</summary>
    IReadOnlyCollection<Character> GetAll();

    Character? Find(string character);
}
