namespace Sumi.Core.Dtos;

/// <summary>Raw comparison of one user stroke against one reference stroke.</summary>
public sealed record StrokeScores(
    double ShapeDist,
    double StartDist,
    double EndDist,
    double AngleDiff,
    double LengthRatio);
