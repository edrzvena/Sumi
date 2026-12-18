using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <param name="VariantId">The accepted handwritten variant that was graded against, or null for the main form.</param>
public sealed record CharacterGradeResult(
    IReadOnlyList<StrokeResult> Strokes,
    int ExpectedStrokeCount,
    int? VariantId)
{
    public bool Passed =>
        Strokes.Count == ExpectedStrokeCount && Strokes.All(s => s.Status == StrokeStatus.Correct);
}
