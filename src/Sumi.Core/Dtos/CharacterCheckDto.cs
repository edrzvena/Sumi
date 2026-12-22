using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <param name="Strokes">Verdict per written stroke, in the order they were written.</param>
/// <param name="Messages">Everything that went wrong, in Indonesian.</param>
public sealed record CharacterCheckDto(
    bool Passed,
    IReadOnlyList<StrokeStatus> Strokes,
    IReadOnlyList<string> Messages);
