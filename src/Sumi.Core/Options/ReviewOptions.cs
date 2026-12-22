namespace Sumi.Core.Options;

/// <summary>Tunable settings of the spaced repetition, from configuration section <see cref="SectionName"/>.</summary>
public sealed class ReviewOptions
{
    public const string SectionName = "Reviews";

    /// <summary>The 21 FSRS-6 parameters, w0 to w20.</summary>
    public double[] Weights { get; init; } = [];

    /// <summary>Chance of still remembering at the moment something is due.</summary>
    public double DesiredRetention { get; init; }

    public int MaxIntervalDays { get; init; }

    /// <summary>Keeps the backlog bearable after a long break.</summary>
    public int MaxPerSession { get; init; }

    /// <summary>Writing correctly within this time plus <see cref="EasySecondsPerStroke"/> counts as easy.</summary>
    public double EasyBaseSeconds { get; init; }

    public double EasySecondsPerStroke { get; init; }
}
