using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <param name="Sound">The answer: Latin letters for kana, the meaning for a kanji, hiragana for a word.</param>
/// <param name="Meaning">What a word means when its reading is asked; null for the other kinds.</param>
/// <param name="Furigana">Hiragana to show above the text when it is not what is asked; otherwise null.</param>
public sealed record ReadingDto(
    string Text, string Sound, ReadingKind Kind, string? Meaning, IReadOnlyList<FuriganaPartDto>? Furigana = null);

/// <param name="Achievement">What the learner can do after this stage, continuing "Setelah tahap ini kamu bisa ...".</param>
public sealed record StageDto(int Order, string Title, string Achievement, IReadOnlyList<LessonSummaryDto> Lessons);

public sealed record LessonSummaryDto(
    string Slug,
    bool IsReviewed,
    IReadOnlyList<ReadingDto> Letters,
    IReadOnlyList<ReadingDto> Quiz);

/// <param name="Known">What was quizzed up to and including this lesson, to take wrong choices from.</param>
/// <param name="NextSlug">The lesson that follows, or null when the learner has to choose what comes next.</param>
public sealed record LessonDto(
    string Slug,
    bool IsReviewed,
    IReadOnlyList<LessonLetterDto> Letters,
    IReadOnlyList<ReadingDto> Quiz,
    IReadOnlyList<ReadingDto> Known,
    string? NextSlug);

/// <param name="Sound">The meaning when it is a kanji.</param>
/// <param name="PrintNote">How the printed form differs from handwriting, or null when it does not.</param>
/// <param name="Words">Words that show how a kanji is read; empty for kana.</param>
public sealed record LessonLetterDto(
    string Character,
    string Sound,
    ReadingKind Kind,
    IReadOnlyList<IReadOnlyList<StrokePointDto>> Strokes,
    string? PrintNote,
    IReadOnlyList<WordDto> Words);

/// <param name="Meaning">In Indonesian, or in English when <paramref name="IsTranslated"/> is false.</param>
public sealed record WordDto(string Written, string Reading, string Meaning, bool IsTranslated, IReadOnlyList<FuriganaPartDto> Furigana);

/// <param name="Ruby">The hiragana above the text, or null when the text is already kana.</param>
public sealed record FuriganaPartDto(string Text, string? Ruby);
