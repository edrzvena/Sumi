using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Entities;

/// <summary>One graded piece of handwriting, kept to tune the grading thresholds.</summary>
public sealed class WritingAttempt
{
    public long Id { get; init; }

    public required string Char { get; init; }

    public required PracticeMode Mode { get; init; }

    public required InputDevice InputDevice { get; init; }

    public required Strictness Strictness { get; init; }

    /// <summary>Everything written so far, in the 109 × 109 reference box, before resampling.</summary>
    public required IReadOnlyList<IReadOnlyList<StrokePoint>> RawStrokes { get; init; }

    /// <summary>
    /// The verdicts given this time: every stroke in manual mode, only the newest one in the others.
    /// </summary>
    public required IReadOnlyList<StrokeResult> Result { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
