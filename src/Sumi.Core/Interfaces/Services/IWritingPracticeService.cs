using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Interfaces.Services;

/// <summary>Judges handwriting and records every graded attempt.</summary>
public interface IWritingPracticeService
{
    /// <summary>
    /// Judges the stroke written after <paramref name="previousStrokes"/>.
    /// Returns null when the character is not available for practice.
    /// </summary>
    Task<StrokeCheckDto?> CheckStrokeAsync(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> previousStrokes,
        IReadOnlyList<StrokePointDto> newStroke,
        PracticeMode mode,
        Strictness strictness,
        InputDevice device);

    /// <summary>
    /// Judges a whole character at once.
    /// Returns null when the character is not available for practice.
    /// </summary>
    Task<CharacterCheckDto?> GradeCharacterAsync(
        string character,
        IReadOnlyList<IReadOnlyList<StrokePointDto>> strokes,
        PracticeMode mode,
        Strictness strictness,
        InputDevice device);
}
