using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <param name="Next">What to write next, or null when this writer is finished.</param>
public sealed record SampleProgressDto(SampleTaskDto? Next, int Done, int Total);

/// <param name="Instruction">How to write the character, in Indonesian.</param>
public sealed record SampleTaskDto(
    string Character,
    string Sound,
    IReadOnlyList<IReadOnlyList<StrokePointDto>> Strokes,
    StrokeStatus Expected,
    int? TargetStroke,
    string Instruction);
