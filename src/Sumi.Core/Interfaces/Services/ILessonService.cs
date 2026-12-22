using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface ILessonService
{
    /// <summary>Every lesson in teaching order.</summary>
    IReadOnlyList<LessonSummaryDto> GetAll();

    LessonDto? Get(string slug);
}
