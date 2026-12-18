using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <summary>
/// Verdict for one user stroke. <see cref="Index"/> and <see cref="MatchedReference"/> are zero-based.
/// <see cref="Scores"/> is null when there was no reference stroke to compare with.
/// </summary>
public sealed record StrokeResult(
    int Index,
    StrokeStatus Status,
    int? MatchedReference,
    MismatchReason? Reason,
    StrokeScores? Scores);
