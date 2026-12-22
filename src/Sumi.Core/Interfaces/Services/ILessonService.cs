using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface ILessonService
{
    /// <summary>Every stage in teaching order, with its lessons for one JLPT level, or all of them when they have none.</summary>
    IReadOnlyList<StageDto> GetStages(int level);

    LessonDto? Get(string slug);
}
