using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <summary>How the grader judged strokes whose right verdict was known in advance.</summary>
/// <param name="Counts">Number of strokes per expected and actual verdict.</param>
/// <param name="CorrectScores">Distance to the reference of every stroke that was meant to be correct.</param>
public sealed record GradingReport(
    IReadOnlyDictionary<(StrokeStatus Expected, StrokeStatus Actual), int> Counts,
    IReadOnlyList<StrokeScores> CorrectScores)
{
    public int Count(StrokeStatus expected, StrokeStatus actual) => Counts.GetValueOrDefault((expected, actual));

    public int Total(StrokeStatus expected) => Counts.Where(c => c.Key.Expected == expected).Sum(c => c.Value);

    /// <summary>Share of strokes judged as expected, or null when there were none.</summary>
    public double? Accuracy(StrokeStatus expected) =>
        Total(expected) is > 0 and var total ? (double)Count(expected, expected) / total : null;
}
