using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using static Sumi.Tests.Helpers.Strokes;

namespace Sumi.Tests.Unit.Services;

public class StrokeGraderTests
{
    // A "T": a horizontal bar, then a vertical bar through its middle.
    private static readonly IReadOnlyList<StrokePoint> Bar = Line((20, 30), (90, 30));
    private static readonly IReadOnlyList<StrokePoint> Post = Line((55, 10), (55, 100));
    private static readonly Character T = Character(Bar, Post);

    private readonly StrokeGrader _grader = new(TestOptions());

    private CharacterGradeResult Grade(
        Character character,
        IReadOnlyList<StrokePoint>[] strokes,
        Strictness strictness = Strictness.Normal,
        InputDevice device = InputDevice.Touch) =>
        _grader.GradeCharacter(character, strokes, strictness, device);

    [Fact]
    public void Reference_strokes_pass()
    {
        var result = Grade(T, [Bar, Post]);

        Assert.True(result.Passed);
        Assert.All(result.Strokes, s => Assert.Equal(StrokeStatus.Correct, s.Status));
    }

    [Fact]
    public void Small_wobble_within_tolerance_still_passes()
    {
        var result = Grade(T, [Line((20, 33), (90, 33)), Line((57, 10), (57, 100))]);

        Assert.True(result.Passed);
    }

    [Fact]
    public void Stroke_drawn_backwards_is_reported_as_reversed()
    {
        var stroke = Grade(T, [Line((90, 30), (20, 30)), Post]).Strokes[0];

        Assert.Equal(StrokeStatus.ReversedDirection, stroke.Status);
        Assert.Equal(0, stroke.MatchedReference);
    }

    [Fact]
    public void Swapped_strokes_are_reported_as_wrong_order_with_the_stroke_they_match()
    {
        var result = Grade(T, [Post, Bar]);

        Assert.False(result.Passed);
        Assert.Equal(StrokeStatus.WrongOrder, result.Strokes[0].Status);
        Assert.Equal(1, result.Strokes[0].MatchedReference);
        Assert.Equal(StrokeStatus.WrongOrder, result.Strokes[1].Status);
        Assert.Equal(0, result.Strokes[1].MatchedReference);
    }

    [Fact]
    public void Stroke_shifted_away_is_a_mismatch_caused_by_its_start_position()
    {
        var stroke = Grade(T, [Line((20, 50), (90, 50)), Post]).Strokes[0];

        Assert.Equal(StrokeStatus.ShapeMismatch, stroke.Status);
        Assert.Equal(MismatchReason.StartPosition, stroke.Reason);
    }

    [Fact]
    public void Stroke_that_stops_early_is_a_mismatch_caused_by_its_length()
    {
        var stroke = Grade(T, [Line((20, 30), (45, 30)), Post]).Strokes[0];

        Assert.Equal(StrokeStatus.ShapeMismatch, stroke.Status);
        Assert.Equal(MismatchReason.Length, stroke.Reason);
    }

    [Fact]
    public void Stroke_that_drifts_at_the_end_is_a_mismatch_caused_by_its_end_position()
    {
        var stroke = Grade(T, [Line((20, 30), (90, 50)), Post]).Strokes[0];

        Assert.Equal(StrokeStatus.ShapeMismatch, stroke.Status);
        Assert.Equal(MismatchReason.EndPosition, stroke.Reason);
    }

    [Fact]
    public void Stroke_with_right_ends_but_wrong_path_is_a_mismatch_caused_by_its_shape()
    {
        // A "V" between the right end points; on average 14 units away from the straight bar.
        var stroke = Grade(T, [Line((20, 30), (55, 60), (90, 30)), Post]).Strokes[0];

        Assert.Equal(StrokeStatus.ShapeMismatch, stroke.Status);
        Assert.Equal(MismatchReason.Shape, stroke.Reason);
    }

    [Fact]
    public void Extra_stroke_fails_the_character_and_has_no_reference()
    {
        var result = Grade(T, [Bar, Post, Line((10, 90), (30, 90))]);

        Assert.False(result.Passed);
        Assert.Equal(2, result.ExpectedStrokeCount);
        Assert.Equal(StrokeStatus.ShapeMismatch, result.Strokes[2].Status);
        Assert.Null(result.Strokes[2].MatchedReference);
        Assert.Null(result.Strokes[2].Scores);
    }

    [Fact]
    public void Missing_stroke_fails_the_character()
    {
        var result = Grade(T, [Bar]);

        Assert.False(result.Passed);
        Assert.Equal(StrokeStatus.Correct, result.Strokes[0].Status);
    }

    [Theory]
    [InlineData(Strictness.Loose, true)]
    [InlineData(Strictness.Normal, false)]
    [InlineData(Strictness.Strict, false)]
    public void Strictness_decides_how_far_a_stroke_may_drift(Strictness strictness, bool passes)
    {
        // 14 units off: inside Loose (18), outside Normal (12) and Strict (8).
        var result = Grade(T, [Line((20, 44), (90, 44)), Post], strictness);

        Assert.Equal(passes, result.Passed);
    }

    [Theory]
    [InlineData(InputDevice.Mouse, true)]
    [InlineData(InputDevice.Touch, false)]
    [InlineData(InputDevice.Stylus, false)]
    public void Mouse_input_gets_looser_thresholds(InputDevice device, bool passes)
    {
        // 14 units off: Normal allows 12, or 18 once multiplied by 1.5 for a mouse.
        var result = Grade(T, [Line((20, 44), (90, 44)), Post], Strictness.Normal, device);

        Assert.Equal(passes, result.Passed);
    }

    [Fact]
    public void Short_stroke_drawn_backwards_is_caught_by_its_direction()
    {
        // Start and end are only 5 apart, so positions alone would accept it.
        var tick = Character(Line((50, 50), (53, 54)));

        var stroke = Grade(tick, [Line((53, 54), (50, 50))]).Strokes[0];

        Assert.Equal(StrokeStatus.ReversedDirection, stroke.Status);
    }

    [Fact]
    public void Direction_is_not_judged_on_strokes_too_short_to_have_one()
    {
        // Reference chord is 2.8, under the 4-unit minimum, so a 90° turn is tolerated.
        var dot = Character(Line((50, 50), (52, 52)));

        var result = Grade(dot, [Line((50, 50), (52, 48))]);

        Assert.True(result.Passed);
    }

    [Fact]
    public void Accepted_handwritten_variant_passes_and_is_identified()
    {
        var corner = Line((20, 30), (90, 30), (90, 80));
        var character = new Character
        {
            Char = "x",
            Codepoint = "00078",
            Script = Script.Kanji,
            Strokes = [Bar, Line((90, 30), (90, 80))],
            Variants = [new StrokeVariant { VariantId = 1, Strokes = [corner] }],
        };

        var result = Grade(character, [corner]);

        Assert.True(result.Passed);
        Assert.Equal(1, result.VariantId);
    }

    [Fact]
    public void Main_form_is_reported_without_a_variant_id()
    {
        Assert.Null(Grade(T, [Bar, Post]).VariantId);
    }

    [Fact]
    public void Next_stroke_is_graded_in_the_context_of_the_strokes_before_it()
    {
        var stroke = _grader.GradeNextStroke(T, [Bar], Line((55, 100), (55, 10)), Strictness.Normal, InputDevice.Touch);

        Assert.Equal(1, stroke.Index);
        Assert.Equal(StrokeStatus.ReversedDirection, stroke.Status);
    }
}
