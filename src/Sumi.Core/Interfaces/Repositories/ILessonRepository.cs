using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface ILessonRepository
{
    /// <summary>Every lesson in teaching order.</summary>
    IReadOnlyList<Lesson> GetAll();

    /// <summary>Every stage in teaching order.</summary>
    IReadOnlyList<Stage> GetStages();
}
