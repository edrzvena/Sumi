using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Tests.Fakes;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class GradingEvaluatorTests
{
    private static readonly IReadOnlyList<StrokePoint> Across = Strokes.Line((20, 30), (80, 30));
    private static readonly IReadOnlyList<StrokePoint> Down = Strokes.Line((50, 20), (50, 90));

    private static readonly GradingEvaluator Evaluator = new(
        new FakeCharacterRepository(Strokes.Character(Across, Down)),
        new StrokeGrader(Strokes.TestOptions()));

    private static StrokeSample Sample(StrokeStatus expected, int? target, params IReadOnlyList<StrokePoint>[] strokes) => new()
    {
        Writer = "A1",
        Char = "x",
        Expected = expected,
        TargetStroke = target,
        InputDevice = InputDevice.Touch,
        RawStrokes = strokes,
        CreatedAt = DateTimeOffset.UnixEpoch,
    };

    [Fact]
    public void Counts_how_each_kind_of_stroke_was_judged()
    {
        var report = Evaluator.Evaluate(
            [
                Sample(StrokeStatus.Correct, null, Across, Down),
                Sample(StrokeStatus.ReversedDirection, 1, Across, [.. Down.Reverse()]),
            ],
            Strictness.Normal);

        Assert.Equal(3, report.Count(StrokeStatus.Correct, StrokeStatus.Correct));
        Assert.Equal(1, report.Count(StrokeStatus.ReversedDirection, StrokeStatus.ReversedDirection));
        Assert.Equal(1, report.Accuracy(StrokeStatus.Correct));
    }

    [Fact]
    public void Swapping_strokes_makes_both_of_them_out_of_order()
    {
        var report = Evaluator.Evaluate([Sample(StrokeStatus.WrongOrder, 0, Down, Across)], Strictness.Normal);

        Assert.Equal(2, report.Count(StrokeStatus.WrongOrder, StrokeStatus.WrongOrder));
    }

    [Fact]
    public void A_deliberate_mistake_that_slips_through_lowers_the_accuracy()
    {
        var report = Evaluator.Evaluate(
            [
                Sample(StrokeStatus.ShapeMismatch, 0, Across, Down),
                Sample(StrokeStatus.ShapeMismatch, 0, Strokes.Line((5, 100), (15, 100)), Down),
            ],
            Strictness.Normal);

        Assert.Equal(1, report.Count(StrokeStatus.ShapeMismatch, StrokeStatus.Correct));
        Assert.Equal(0.5, report.Accuracy(StrokeStatus.ShapeMismatch));
    }

    [Fact]
    public void Measures_how_far_correct_handwriting_strays_from_the_reference()
    {
        var shifted = Strokes.Line((23, 34), (83, 34));

        var report = Evaluator.Evaluate([Sample(StrokeStatus.Correct, null, shifted, Down)], Strictness.Normal);

        Assert.Equal([0, 5], report.CorrectScores.Select(s => Math.Round(s.StartDist, 6)).Order());
    }

    [Fact]
    public void Accuracy_is_unknown_without_samples()
    {
        Assert.Null(Evaluator.Evaluate([], Strictness.Normal).Accuracy(StrokeStatus.Correct));
    }
}
