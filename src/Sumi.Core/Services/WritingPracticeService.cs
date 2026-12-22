using Sumi.Core.Dtos;
using Sumi.Core.Entities;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Providers;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class WritingPracticeService(
    ICharacterRepository characters,
    StrokeGrader grader,
    IWritingAttemptRecorder recorder,
    TimeProvider time)
    : IWritingPracticeService
{
    public async Task<StrokeCheckDto?> CheckStrokeAsync(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> previousStrokes,
        IReadOnlyList<StrokePointDto> newStroke,
        PracticeMode mode,
        Strictness strictness,
        InputDevice device)
    {
        if (characters.Find(character) is not { } reference)
            return null;

        if (previousStrokes.Count >= reference.StrokeCount)
            return new StrokeCheckDto(
                StrokeStatus.ShapeMismatch, StrokeFeedback.TooManyStrokes(reference.StrokeCount), false);

        var previous = previousStrokes.Select(s => s.ToEntities()).ToList();
        var stroke = newStroke.ToEntities();
        var result = grader.GradeNextStroke(reference, previous, stroke, strictness, device);
        await RecordAsync(reference, [.. previous, stroke], [result], mode, strictness, device);

        // Previous strokes were accepted when they were written; they are not judged again here,
        // so switching strictness or device halfway never invalidates them.
        var isComplete = result.Status == StrokeStatus.Correct
            && previousStrokes.Count + 1 == reference.StrokeCount;
        return new StrokeCheckDto(result.Status, StrokeFeedback.Describe(result, reference), isComplete);
    }

    public async Task<CharacterCheckDto?> GradeCharacterAsync(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        PracticeMode mode,
        Strictness strictness,
        InputDevice device)
    {
        if (characters.Find(character) is not { } reference)
            return null;

        var written = strokes.Select(s => s.ToEntities()).ToList();
        var result = grader.GradeCharacter(reference, written, strictness, device);
        await RecordAsync(reference, written, result.Strokes, mode, strictness, device);

        return new CharacterCheckDto(
            result.Passed,
            result.Strokes.Select(s => s.Status).ToList(),
            StrokeFeedback.Describe(result, reference));
    }

    private Task RecordAsync(
        Character character,
        IReadOnlyList<IReadOnlyList<StrokePoint>> strokes,
        IReadOnlyList<StrokeResult> result,
        PracticeMode mode,
        Strictness strictness,
        InputDevice device) =>
        recorder.RecordAsync(new WritingAttempt
        {
            Char = character.Char,
            Mode = mode,
            InputDevice = device,
            Strictness = strictness,
            RawStrokes = strokes,
            Result = result,
            CreatedAt = time.GetUtcNow(),
        });
}
