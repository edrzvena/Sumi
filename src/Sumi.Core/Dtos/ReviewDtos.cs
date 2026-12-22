using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

public sealed record MemoryDto(double Stability, double Difficulty, DateTimeOffset ReviewedAt);

/// <param name="Memory">What the previous review returned, or null for the first one.</param>
/// <param name="Passed">False when the learner gave up.</param>
/// <param name="HadMistake">Passed, but only after a mistake or after seeing the example.</param>
/// <param name="Seconds">Time taken, or null when unknown.</param>
public sealed record ReviewResultDto(
    string Item, ReviewKind Kind, MemoryDto? Memory, bool Passed, bool HadMistake, double? Seconds);

public sealed record ScheduledReviewDto(string Item, ReviewKind Kind, MemoryDto Memory, DateTimeOffset DueAt);

/// <param name="Readings">What nearby lessons quiz, to take wrong choices from.</param>
public sealed record ReviewCardsDto(IReadOnlyList<ReviewCardDto> Cards, IReadOnlyList<ReadingDto> Readings);

/// <param name="Text">What to show; the item itself, except for vocabulary.</param>
/// <param name="Furigana">Only for vocabulary, whose reading is not asked.</param>
/// <param name="Hint">The other letters of its group, when several letters share the sound; otherwise null.</param>
/// <param name="Strokes">Empty for words and combinations of letters, which are only read.</param>
public sealed record ReviewCardDto(
    string Item,
    string Text,
    string Sound,
    ReadingKind ReadingKind,
    string? Meaning,
    string Script,
    string? Hint,
    IReadOnlyList<FuriganaPartDto>? Furigana,
    IReadOnlyList<IReadOnlyList<StrokePointDto>> Strokes);
