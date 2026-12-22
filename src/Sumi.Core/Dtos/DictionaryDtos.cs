namespace Sumi.Core.Dtos;

/// <param name="Meaning">In Indonesian, or in English when <paramref name="IsTranslated"/> is false; null when unknown.</param>
/// <param name="LessonSlug">Set for kana, which are in lessons instead of the dictionary.</param>
public sealed record KanjiSummaryDto(string Char, string? Meaning, bool IsTranslated, int StrokeCount, string? LessonSlug);

/// <param name="WholeWords">Words where the kanji has no reading of its own.</param>
/// <param name="IrregularWords">Words that use a reading the kanji is not listed with.</param>
/// <param name="Strokes">Empty when unknown.</param>
public sealed record KanjiPageDto(
    string Char,
    string? Meaning,
    bool IsTranslated,
    int StrokeCount,
    int? Grade,
    int? OldJlptLevel,
    IReadOnlyList<KanjiReadingDto> Readings,
    IReadOnlyList<WordDto> WholeWords,
    IReadOnlyList<WordDto> IrregularWords,
    IReadOnlyList<KanjiPartDto> Parts,
    IReadOnlyList<IReadOnlyList<StrokePointDto>> Strokes);

public sealed record KanjiReadingDto(string Reading, string Latin, bool IsChinese, IReadOnlyList<WordDto> Words);

public sealed record KanjiPartDto(string Key, string Display, int StrokeCount);

public sealed record DictionaryResultsDto(IReadOnlyList<KanjiSummaryDto> Kanji, IReadOnlyList<WordDto> Words);

/// <param name="Total">How many kanji match; the list may be shorter.</param>
/// <param name="PossibleParts">Keys of parts that can still be added without ending up empty.</param>
public sealed record PartsResultDto(IReadOnlyList<KanjiSummaryDto> Kanji, int Total, IReadOnlyList<string> PossibleParts);
