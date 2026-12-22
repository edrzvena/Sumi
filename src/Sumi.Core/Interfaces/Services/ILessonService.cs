using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface ILessonService
{
    /// <summary>Every stage with its lessons, in teaching order.</summary>
    IReadOnlyList<StageDto> GetStages();

    LessonDto? Get(string slug);
}
