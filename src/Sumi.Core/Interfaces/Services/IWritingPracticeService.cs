using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Interfaces.Services;

public interface IWritingPracticeService
{
    /// <summary>
    /// Judges the stroke written after <paramref name="previousStrokes"/>.
    /// Returns null when the character is not available for practice.
    /// </summary>
    StrokeCheckDto? CheckStroke(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> previousStrokes,
        IReadOnlyList<StrokePointDto> newStroke,
        Strictness strictness,
        InputDevice device);

    /// <summary>
    /// Judges a whole character at once.
    /// Returns null when the character is not available for practice.
    /// </summary>
    CharacterCheckDto? GradeCharacter(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        Strictness strictness,
        InputDevice device);
}
