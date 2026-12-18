using Sumi.Core.Enums;

namespace Sumi.Core.Options;

/// <summary>
/// Tunable grading thresholds. Values live in configuration (section <see cref="SectionName"/>),
/// never in code, because they are re-tuned from real handwriting data.
/// Distances are in units of the 109 × 109 reference box.
/// </summary>
public sealed class StrokeGradingOptions
{
    public const string SectionName = "StrokeGrading";

    /// <summary>Number of evenly spaced points each stroke is resampled to before comparing.</summary>
    public int ResamplePoints { get; init; }

    /// <summary>Loosens every threshold when the stroke was drawn with a mouse.</summary>
    public double MouseMultiplier { get; init; }

    /// <summary>
    /// A stroke counts as reversed only when its distance to the reversed reference is below
    /// this fraction of its distance to the reference as written.
    /// </summary>
    public double ReverseDominanceRatio { get; init; }

    /// <summary>Reference strokes whose start and end are closer than this skip the angle check.</summary>
    public double AngleMinChordLength { get; init; }

    public StrokeThresholds Loose { get; init; } = new();
    public StrokeThresholds Normal { get; init; } = new();
    public StrokeThresholds Strict { get; init; } = new();

    public StrokeThresholds For(Strictness strictness, InputDevice device)
    {
        var thresholds = strictness switch
        {
            Strictness.Loose => Loose,
            Strictness.Normal => Normal,
            Strictness.Strict => Strict,
            _ => throw new ArgumentOutOfRangeException(nameof(strictness)),
        };
        return device == InputDevice.Mouse ? thresholds.Loosen(MouseMultiplier) : thresholds;
    }
}

public sealed class StrokeThresholds
{
    public double ShapeDist { get; init; }
    public double StartDist { get; init; }
    public double EndDist { get; init; }
    public double AngleDiffDeg { get; init; }
    public double LengthRatioMin { get; init; }
    public double LengthRatioMax { get; init; }

    public StrokeThresholds Loosen(double factor) => new()
    {
        ShapeDist = ShapeDist * factor,
        StartDist = StartDist * factor,
        EndDist = EndDist * factor,
        AngleDiffDeg = AngleDiffDeg * factor,
        LengthRatioMin = LengthRatioMin / factor,
        LengthRatioMax = LengthRatioMax * factor,
    };
}
