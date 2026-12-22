using Sumi.Core.Dtos;

namespace Sumi.Web.ViewModels;

/// <summary>Upper bounds on what a hand can plausibly write, to keep requests small.</summary>
public static class StrokeLimits
{
    private const int MaxPointsPerStroke = 5000;
    private const int MaxStrokes = 50;

    public static bool IsValid(StrokePointDto[]? stroke) => stroke is { Length: > 0 and <= MaxPointsPerStroke };

    public static bool AreValid(StrokePointDto[][] strokes) => strokes.Length <= MaxStrokes && strokes.All(IsValid);
}
