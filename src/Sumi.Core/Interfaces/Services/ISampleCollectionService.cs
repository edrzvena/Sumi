using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Interfaces.Services;

/// <summary>Guides testers through writing labelled samples for tuning the grader.</summary>
public interface ISampleCollectionService
{
    Task<SampleProgressDto> GetProgressAsync(string writer);

    /// <summary>
    /// Stores a sample when it answers the writer's current task, then returns the progress.
    /// A sample for another task (such as one sent twice) is ignored.
    /// Returns null when the number of strokes does not fit the character.
    /// </summary>
    Task<SampleProgressDto?> SaveAsync(
        string writer,
        string character,
        StrokeStatus expected,
        int? targetStroke,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        InputDevice device);
}
