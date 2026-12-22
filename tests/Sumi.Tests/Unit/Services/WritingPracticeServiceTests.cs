using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Tests.Fakes;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class WritingPracticeServiceTests
{
    private static readonly StrokePointDto[] Across = [new(20, 30), new(80, 30)];
    private static readonly StrokePointDto[] Down = [new(50, 20), new(50, 90)];

    // Two strokes: left to right, then top to bottom.
    private static readonly WritingPracticeService Service = new(
        new FakeCharacterRepository(Strokes.Character(
            Strokes.Line((20, 30), (80, 30)),
            Strokes.Line((50, 20), (50, 90)))),
        new StrokeGrader(Strokes.TestOptions()));

    private static StrokeCheckDto? Check(StrokePointDto[][] previous, StrokePointDto[] stroke, string character = "x") =>
        Service.CheckStroke(character, previous, stroke, Strictness.Normal, InputDevice.Touch);

    [Fact]
    public void Unknown_character_gives_nothing()
    {
        Assert.Null(Service.GradeCharacter("?", [Across], Strictness.Normal, InputDevice.Touch));
        Assert.Null(Check([], Across, "?"));
    }

    [Fact]
    public void Correct_stroke_has_no_message_and_does_not_finish_the_character()
    {
        Assert.Equal(new StrokeCheckDto(StrokeStatus.Correct, null, false), Check([], Across));
    }

    [Fact]
    public void Last_correct_stroke_finishes_the_character()
    {
        Assert.Equal(new StrokeCheckDto(StrokeStatus.Correct, null, true), Check([Across], Down));
    }

    [Fact]
    public void Wrong_last_stroke_is_explained_and_does_not_finish_the_character()
    {
        Assert.Equal(
            new StrokeCheckDto(
                StrokeStatus.ReversedDirection, "Goresan ke-2 seharusnya ditulis dari atas ke bawah.", false),
            Check([Across], [.. Down.Reverse()]));
    }

    [Fact]
    public void Extra_stroke_is_rejected_with_the_real_stroke_count()
    {
        Assert.Equal(
            new StrokeCheckDto(StrokeStatus.ShapeMismatch, "Huruf ini hanya punya 2 goresan.", false),
            Check([Across, Down], Across));
    }

    [Fact]
    public void Whole_character_passes_when_every_stroke_is_correct()
    {
        var result = Service.GradeCharacter("x", [Across, Down], Strictness.Normal, InputDevice.Touch)!;

        Assert.True(result.Passed);
        Assert.Equal([StrokeStatus.Correct, StrokeStatus.Correct], result.Strokes);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public void Whole_character_reports_every_mistake_at_once()
    {
        var result = Service.GradeCharacter(
            "x", [[.. Across.Reverse()], [.. Down.Reverse()]], Strictness.Normal, InputDevice.Touch)!;

        Assert.False(result.Passed);
        Assert.Equal([StrokeStatus.ReversedDirection, StrokeStatus.ReversedDirection], result.Strokes);
        Assert.Equal(2, result.Messages.Count);
    }
}
