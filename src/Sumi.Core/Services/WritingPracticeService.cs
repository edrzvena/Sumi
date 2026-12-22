using Sumi.Core.Dtos;
using Sumi.Core.Enums;
using Sumi.Core.Interfaces.Repositories;
using Sumi.Core.Interfaces.Services;
using Sumi.Core.Mappers;

namespace Sumi.Core.Services;

public sealed class WritingPracticeService(ICharacterRepository characters, StrokeGrader grader)
    : IWritingPracticeService
{
    public StrokeCheckDto? CheckStroke(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> previousStrokes,
        IReadOnlyList<StrokePointDto> newStroke,
        Strictness strictness,
        InputDevice device)
    {
        if (characters.Find(character) is not { } reference)
            return null;

        if (previousStrokes.Count >= reference.StrokeCount)
            return new StrokeCheckDto(
                StrokeStatus.ShapeMismatch, StrokeFeedback.TooManyStrokes(reference.StrokeCount), false);

        var result = grader.GradeNextStroke(
            reference,
            previousStrokes.Select(s => s.ToEntities()).ToList(),
            newStroke.ToEntities(),
            strictness,
            device);

        // Previous strokes were accepted when they were written; they are not judged again here,
        // so switching strictness or device halfway never invalidates them.
        var isComplete = result.Status == StrokeStatus.Correct
            && previousStrokes.Count + 1 == reference.StrokeCount;
        return new StrokeCheckDto(result.Status, StrokeFeedback.Describe(result, reference), isComplete);
    }

    public CharacterCheckDto? GradeCharacter(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        Strictness strictness,
        InputDevice device)
    {
        if (characters.Find(character) is not { } reference)
            return null;

        var result = grader.GradeCharacter(
            reference, strokes.Select(s => s.ToEntities()).ToList(), strictness, device);
        return new CharacterCheckDto(
            result.Passed,
            result.Strokes.Select(s => s.Status).ToList(),
            StrokeFeedback.Describe(result, reference));
    }
}
