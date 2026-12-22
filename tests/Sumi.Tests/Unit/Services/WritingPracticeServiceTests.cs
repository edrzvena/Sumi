using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Services;
using Sumi.Tests.Fakes;
using Sumi.Tests.Helpers;

namespace Sumi.Tests.Unit.Services;

public class WritingPracticeServiceTests
{
    private static readonly StrokePointDto[] Across = [new(20, 30), new(80, 30)];
    private static readonly StrokePointDto[] Down = [new(50, 20), new(50, 90)];

    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly FakeWritingAttemptRecorder _recorder = new();

    // Two strokes: left to right, then top to bottom.
    private WritingPracticeService Service => new(
        new FakeCharacterRepository(Strokes.Character(
            Strokes.Line((20, 30), (80, 30)),
            Strokes.Line((50, 20), (50, 90)))),
        new StrokeGrader(Strokes.TestOptions()),
        _recorder,
        new FixedTime());

    private Task<StrokeCheckDto?> Check(StrokePointDto[][] previous, StrokePointDto[] stroke, string character = "x") =>
        Service.CheckStrokeAsync(character, previous, stroke, PracticeMode.Guided, Strictness.Normal, InputDevice.Touch);

    [Fact]
    public async Task Unknown_character_gives_nothing()
    {
        Assert.Null(await Service.GradeCharacterAsync("?", [Across], PracticeMode.Manual, Strictness.Normal, InputDevice.Touch));
        Assert.Null(await Check([], Across, "?"));
    }

    [Fact]
    public async Task Correct_stroke_has_no_message_and_does_not_finish_the_character()
    {
        Assert.Equal(new StrokeCheckDto(StrokeStatus.Correct, null, false), await Check([], Across));
    }

    [Fact]
    public async Task Last_correct_stroke_finishes_the_character()
    {
        Assert.Equal(new StrokeCheckDto(StrokeStatus.Correct, null, true), await Check([Across], Down));
    }

    [Fact]
    public async Task Wrong_last_stroke_is_explained_and_does_not_finish_the_character()
    {
        Assert.Equal(
            new StrokeCheckDto(
                StrokeStatus.ReversedDirection, "Goresan ke-2 seharusnya ditulis dari atas ke bawah.", false),
            await Check([Across], [.. Down.Reverse()]));
    }

    [Fact]
    public async Task Extra_stroke_is_rejected_with_the_real_stroke_count()
    {
        Assert.Equal(
            new StrokeCheckDto(StrokeStatus.ShapeMismatch, "Huruf ini hanya punya 2 goresan.", false),
            await Check([Across, Down], Across));
    }

    [Fact]
    public async Task Whole_character_passes_when_every_stroke_is_correct()
    {
        var result = (await Service.GradeCharacterAsync("x", [Across, Down], PracticeMode.Manual, Strictness.Normal, InputDevice.Touch))!;

        Assert.True(result.Passed);
        Assert.Equal([StrokeStatus.Correct, StrokeStatus.Correct], result.Strokes);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public async Task Whole_character_reports_every_mistake_at_once()
    {
        var result = (await Service.GradeCharacterAsync(
            "x", [[.. Across.Reverse()], [.. Down.Reverse()]], PracticeMode.Manual, Strictness.Normal, InputDevice.Touch))!;

        Assert.False(result.Passed);
        Assert.Equal([StrokeStatus.ReversedDirection, StrokeStatus.ReversedDirection], result.Strokes);
        Assert.Equal(2, result.Messages.Count);
    }

    [Fact]
    public async Task Checked_stroke_is_recorded_with_everything_written_so_far()
    {
        await Check([Across], [.. Down.Reverse()]);

        var attempt = Assert.Single(_recorder.Attempts);
        Assert.Equal(
            ("x", PracticeMode.Guided, InputDevice.Touch, Strictness.Normal, Now),
            (attempt.Char, attempt.Mode, attempt.InputDevice, attempt.Strictness, attempt.CreatedAt));
        Assert.Equal(2, attempt.RawStrokes.Count);
        Assert.Equal(new StrokePoint(50, 90), attempt.RawStrokes[1][0]);

        var result = Assert.Single(attempt.Result);
        Assert.Equal((1, StrokeStatus.ReversedDirection), (result.Index, result.Status));
        Assert.NotNull(result.Scores);
    }

    [Fact]
    public async Task Graded_character_is_recorded_once_with_every_verdict()
    {
        await Service.GradeCharacterAsync("x", [Across, Down], PracticeMode.Manual, Strictness.Strict, InputDevice.Mouse);

        var attempt = Assert.Single(_recorder.Attempts);
        Assert.Equal(2, attempt.RawStrokes.Count);
        Assert.Equal([StrokeStatus.Correct, StrokeStatus.Correct], attempt.Result.Select(r => r.Status));
    }

    [Fact]
    public async Task Nothing_is_recorded_when_nothing_was_graded()
    {
        await Check([], Across, "?");
        await Check([Across, Down], Across);

        Assert.Empty(_recorder.Attempts);
    }
}
