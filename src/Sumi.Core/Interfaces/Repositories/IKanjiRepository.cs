using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface IKanjiRepository
{
    Kanji? Find(string character);
}
