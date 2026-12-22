namespace Sumi.Core.Dtos;

public sealed record VocabularyTopicDto(string Title, IReadOnlyList<VocabularyLessonSummaryDto> Lessons);

public sealed record VocabularyLessonSummaryDto(string Slug, int WordCount);

/// <param name="Known">Meanings of words and sentences in this and nearby lessons, to take wrong choices from.</param>
/// <param name="NextSlug">The lesson that follows, or null for the last one.</param>
public sealed record VocabularyLessonDto(
    string Slug,
    int Level,
    string Topic,
    IReadOnlyList<VocabularyWordDto> Words,
    IReadOnlyList<ReadingDto> Known,
    string? NextSlug);

public sealed record VocabularyWordDto(string Id, WordDto Word, SentenceDto? Example);

/// <param name="Meaning">In Indonesian.</param>
public sealed record SentenceDto(string Meaning, IReadOnlyList<FuriganaPartDto> Furigana);
