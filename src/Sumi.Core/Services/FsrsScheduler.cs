using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Options;

namespace Sumi.Core.Services;

/// <summary>
/// The FSRS-6 memory model (https://github.com/open-spaced-repetition/awesome-fsrs/wiki/The-Algorithm),
/// following py-fsrs. There are no learning steps: the shortest interval is one day.
/// </summary>
public sealed class FsrsScheduler
{
    private const int WeightCount = 21;
    private const double MinStability = 0.001;

    private readonly double[] _w;
    private readonly double _retention;
    private readonly int _maxIntervalDays;
    private readonly double _decay;
    private readonly double _factor;

    public FsrsScheduler(ReviewOptions options)
    {
        if (options.Weights.Length != WeightCount)
            throw new ArgumentException($"FSRS-6 needs {WeightCount} weights, got {options.Weights.Length}.", nameof(options));

        _w = options.Weights;
        _retention = options.DesiredRetention;
        _maxIntervalDays = options.MaxIntervalDays;
        _decay = -_w[20];
        _factor = Math.Pow(0.9, 1 / _decay) - 1;
    }

    /// <param name="memory">The state after the previous review, or null for the first one.</param>
    public MemoryState Review(MemoryState? memory, ReviewRating rating, DateTimeOffset now)
    {
        if (memory is null)
            return new MemoryState(
                Math.Max(_w[(int)rating - 1], MinStability),
                Math.Clamp(InitialDifficulty(rating), 1, 10),
                now);

        var days = Math.Max(0, (int)(now - memory.ReviewedAt).TotalDays);
        var stability = days == 0 ? SameDay(memory.Stability, rating)
            : rating == ReviewRating.Again ? Forgotten(memory, days)
            : Recalled(memory, rating, days);
        return new MemoryState(Math.Max(stability, MinStability), NextDifficulty(memory.Difficulty, rating), now);
    }

    public int IntervalDays(MemoryState memory)
    {
        var days = memory.Stability / _factor * (Math.Pow(_retention, 1 / _decay) - 1);
        return (int)Math.Clamp(Math.Round(days), 1, _maxIntervalDays);
    }

    private double Retrievability(MemoryState memory, int days) =>
        Math.Pow(1 + _factor * days / memory.Stability, _decay);

    private double SameDay(double stability, ReviewRating rating)
    {
        var increase = Math.Exp(_w[17] * ((int)rating - 3 + _w[18])) * Math.Pow(stability, -_w[19]);
        return stability * (rating == ReviewRating.Again ? increase : Math.Max(increase, 1));
    }

    private double Recalled(MemoryState memory, ReviewRating rating, int days)
    {
        var modifier = rating switch
        {
            ReviewRating.Hard => _w[15],
            ReviewRating.Easy => _w[16],
            _ => 1,
        };
        return memory.Stability * (1
            + Math.Exp(_w[8])
            * (11 - memory.Difficulty)
            * Math.Pow(memory.Stability, -_w[9])
            * (Math.Exp((1 - Retrievability(memory, days)) * _w[10]) - 1)
            * modifier);
    }

    private double Forgotten(MemoryState memory, int days)
    {
        var longTerm = _w[11]
            * Math.Pow(memory.Difficulty, -_w[12])
            * (Math.Pow(memory.Stability + 1, _w[13]) - 1)
            * Math.Exp((1 - Retrievability(memory, days)) * _w[14]);
        return Math.Min(longTerm, memory.Stability / Math.Exp(_w[17] * _w[18]));
    }

    private double InitialDifficulty(ReviewRating rating) => _w[4] - Math.Exp(_w[5] * ((int)rating - 1)) + 1;

    private double NextDifficulty(double difficulty, ReviewRating rating)
    {
        var change = -_w[6] * ((int)rating - 3);
        var damped = difficulty + (10 - difficulty) * change / 9;
        return Math.Clamp(_w[7] * InitialDifficulty(ReviewRating.Easy) + (1 - _w[7]) * damped, 1, 10);
    }
}
