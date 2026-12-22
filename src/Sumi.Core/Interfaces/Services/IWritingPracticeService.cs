using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Interfaces.Services;

public interface IWritingPracticeService
{
    /// <summary>Returns null when the character is not available for practice.</summary>
    PracticeCharacterDto? GetCharacter(string character);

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
}
