using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Options;

namespace Sumi.Tests.Helpers;

public static class Strokes
{
    public static IReadOnlyList<StrokePoint> Line(params (double X, double Y)[] points) =>
        points.Select(p => new StrokePoint(p.X, p.Y)).ToArray();

    public static Character Character(params IReadOnlyList<StrokePoint>[] strokes) => new()
    {
        Char = "x",
        Codepoint = "00078",
        Script = Script.Kanji,
        Strokes = strokes,
    };

    /// <summary>Fixed thresholds for unit tests, so tuning the real configuration never breaks them.</summary>
    public static StrokeGradingOptions TestOptions() => new()
    {
        ResamplePoints = 16,
        MouseMultiplier = 1.5,
        ReverseDominanceRatio = 0.5,
        AngleMinChordLength = 4,
        Loose = new() { ShapeDist = 15, StartDist = 18, EndDist = 18, AngleDiffDeg = 40, LengthRatioMin = 0.5, LengthRatioMax = 1.9 },
        Normal = new() { ShapeDist = 10, StartDist = 12, EndDist = 12, AngleDiffDeg = 30, LengthRatioMin = 0.6, LengthRatioMax = 1.6 },
        Strict = new() { ShapeDist = 6, StartDist = 8, EndDist = 8, AngleDiffDeg = 20, LengthRatioMin = 0.75, LengthRatioMax = 1.35 },
    };
}
