using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Infrastructure.Repositories;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class ReviewServiceTests
{
    private static readonly ReviewService Service = new(
        new SeedLessonRepository(), new SeedCharacterRepository(), new FsrsScheduler(AppSettings.Reviews()),
        AppSettings.Reviews(), TimeProvider.System);

    private static double Stability(ReviewKind kind = ReviewKind.Write, bool passed = true, bool mistake = false, double? seconds = null) =>
        Assert.Single(Service.Schedule([new ReviewResultDto("あ", kind, null, passed, mistake, seconds)])).Memory.Stability;

    [Fact]
    public void Failing_struggling_passing_and_passing_fast_are_rated_apart()
    {
        double[] stabilities = [Stability(passed: false), Stability(mistake: true), Stability(seconds: 60), Stability(seconds: 1)];

        Assert.Equal(stabilities.Order(), stabilities);
        Assert.Equal(4, stabilities.Distinct().Count());
    }

    [Fact]
    public void Mistake_is_never_easy_and_neither_is_multiple_choice()
    {
        Assert.Equal(Stability(mistake: true), Stability(mistake: true, seconds: 1));
        Assert.Equal(Stability(ReviewKind.Read), Stability(ReviewKind.Read, seconds: 1));
        Assert.Equal(Stability(ReviewKind.Listen), Stability(ReviewKind.Listen, seconds: 1));
    }

    [Fact]
    public void Scheduled_review_is_due_after_its_interval_and_keeps_its_identity()
    {
        var scheduled = Assert.Single(Service.Schedule([new ReviewResultDto("きゃ", ReviewKind.Read, null, true, false, null)]));

        Assert.Equal(("きゃ", ReviewKind.Read), (scheduled.Item, scheduled.Kind));
        Assert.Equal(TimeSpan.FromDays(2), scheduled.DueAt - scheduled.Memory.ReviewedAt);
    }

    [Fact]
    public void Card_names_the_script_and_carries_strokes_only_for_single_letters()
    {
        var cards = Service.GetCards(["ア", "きゃ", "missing"]).Cards;

        Assert.Equal([("ア", "a", "katakana", 2), ("きゃ", "kya", "hiragana", 0)],
            cards.Select(c => (c.Item, c.Sound, c.Script, c.Strokes.Count)));
    }

    [Theory]
    [InlineData("じ", "baris za")]
    [InlineData("ぢ", "baris da")]
    [InlineData("か", null)]
    public void Letters_that_share_a_sound_are_told_apart_by_their_lesson(string letter, string? hint)
    {
        Assert.Equal(hint, Assert.Single(Service.GetCards([letter]).Cards).Hint);
    }
}
