using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

/// <summary>Expected numbers come from the tests of py-fsrs, the reference implementation.</summary>
public class FsrsSchedulerTests
{
    private const ReviewRating Again = ReviewRating.Again;
    private const ReviewRating Hard = ReviewRating.Hard;
    private const ReviewRating Good = ReviewRating.Good;
    private const ReviewRating Easy = ReviewRating.Easy;

    private static readonly DateTimeOffset Start = new(2022, 11, 29, 12, 30, 0, TimeSpan.Zero);
    private static readonly FsrsScheduler Scheduler = new(AppSettings.Reviews());

    [Fact]
    public void Memory_state_matches_the_reference_implementation()
    {
        MemoryState? memory = null;
        var now = Start;
        foreach (var (rating, days) in new[] { (Again, 0), (Good, 0), (Good, 1), (Good, 3), (Good, 8), (Good, 21) })
        {
            now = now.AddDays(days);
            memory = Scheduler.Review(memory, rating, now);
        }

        Assert.Equal(53.62691, memory!.Stability, 1e-4);
        Assert.Equal(6.3574867, memory.Difficulty, 1e-4);
    }

    [Fact]
    public void Intervals_match_the_reference_implementation()
    {
        // The reference shows 0 for reviews it repeats within the day; this scheduler never does that.
        int[] expected = [0, 2, 11, 46, 163, 498, 0, 0, 2, 4, 7, 12, 21];
        ReviewRating[] ratings = [Good, Good, Good, Good, Good, Good, Again, Again, Good, Good, Good, Good, Good];

        MemoryState? memory = null;
        var now = Start;
        for (var i = 0; i < ratings.Length; i++)
        {
            memory = Scheduler.Review(memory, ratings[i], now);
            if (expected[i] > 0)
                Assert.Equal(expected[i], Scheduler.IntervalDays(memory));
            now = now.AddDays(expected[i]);
        }
    }

    [Fact]
    public void Better_ratings_wait_longer_but_never_less_than_a_day()
    {
        var days = new[] { Again, Hard, Good, Easy }
            .Select(r => Scheduler.IntervalDays(Scheduler.Review(null, r, Start)))
            .ToList();

        Assert.Equal(days.Order(), days);
        Assert.Equal(1, days[0]);
        Assert.True(days[3] > days[2]);
    }

    [Fact]
    public void Repeated_easy_reviews_keep_difficulty_in_range()
    {
        MemoryState? memory = null;
        for (var i = 0; i < 10; i++)
            memory = Scheduler.Review(memory, Easy, Start.AddMicroseconds(i));

        Assert.Equal(1.0, memory!.Difficulty);
    }

    [Fact]
    public void Same_day_hard_review_does_not_weaken_the_memory()
    {
        var first = Scheduler.Review(null, Good, Start);

        Assert.Equal(first.Stability, Scheduler.Review(first, Hard, Start.AddMinutes(1)).Stability);
    }

    [Fact]
    public void Clock_running_backwards_counts_as_the_same_day()
    {
        var first = Scheduler.Review(null, Good, Start);

        Assert.Equal(
            Scheduler.Review(first, Good, Start).Stability,
            Scheduler.Review(first, Good, Start.AddDays(-3)).Stability);
    }
}
