using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface ICharacterRepository
{
    Character? Find(string character);
}
