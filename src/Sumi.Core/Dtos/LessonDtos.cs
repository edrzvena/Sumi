namespace Sumi.Core.Dtos;

public sealed record ReadingDto(string Text, string Sound);

/// <param name="Achievement">What the learner can do after this stage, continuing "Setelah tahap ini kamu bisa ...".</param>
public sealed record StageDto(int Order, string Title, string Achievement, IReadOnlyList<LessonSummaryDto> Lessons);

public sealed record LessonSummaryDto(
    string Slug,
    string Title,
    bool IsReviewed,
    IReadOnlyList<ReadingDto> Letters,
    IReadOnlyList<ReadingDto> Quiz);

/// <param name="KnownSounds">Distinct sounds quizzed up to and including this lesson.</param>
/// <param name="NextSlug">The lesson that follows, or null for the last one.</param>
public sealed record LessonDto(
    string Slug,
    string Title,
    bool IsReviewed,
    IReadOnlyList<LessonLetterDto> Letters,
    IReadOnlyList<ReadingDto> Quiz,
    IReadOnlyList<string> KnownSounds,
    string? NextSlug);

/// <param name="PrintNote">How the printed form differs from handwriting, or null when it does not.</param>
public sealed record LessonLetterDto(
    string Character,
    string Sound,
    IReadOnlyList<IReadOnlyList<StrokePointDto>> Strokes,
    string? PrintNote);
