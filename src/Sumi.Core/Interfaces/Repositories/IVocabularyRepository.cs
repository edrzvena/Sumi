using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface IVocabularyRepository
{
    /// <summary>Every lesson in teaching order, the easiest level first.</summary>
    IReadOnlyList<VocabularyLesson> GetAll();
}
