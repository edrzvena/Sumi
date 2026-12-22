namespace Sumi.Core.Entities;

/// <param name="Meaning">In Indonesian, or null while it has not been translated.</param>
/// <param name="Onyomi">Readings from Chinese, in katakana.</param>
/// <param name="Kunyomi">Native readings in hiragana; a dot separates the okurigana, as in <c>よ.む</c>.</param>
/// <param name="Grade">1 to 6 for primary school, 8 for the other everyday kanji, higher for names, or null.</param>
/// <param name="Frequency">1 is the most used in newspapers; null outside the top 2,500.</param>
/// <param name="OldJlptLevel">Level in the tests before 2010, from 4 (easiest) to 1; null when not tested.</param>
/// <param name="Parts">Keys of the <see cref="KanjiPart"/>s it is made of.</param>
public sealed record DictionaryKanji(
    string Char,
    string? Meaning,
    IReadOnlyList<string> MeaningsEn,
    IReadOnlyList<string> Onyomi,
    IReadOnlyList<string> Kunyomi,
    int StrokeCount,
    int? Grade,
    int? Frequency,
    int? OldJlptLevel,
    IReadOnlyList<string> Parts);

/// <param name="Id">Entry number in JMdict.</param>
/// <param name="Reading">The whole word in kana, never put together from separate kanji readings.</param>
/// <param name="Meaning">In Indonesian, or null while it has not been translated.</param>
public sealed record DictionaryWord(
    string Id,
    string Written,
    string Reading,
    string? Meaning,
    IReadOnlyList<string> MeaningsEn,
    IReadOnlyList<FuriganaPart> Furigana);

/// <summary>A small piece that kanji are made of.</summary>
/// <param name="Key">How RADKFILE writes it, sometimes with a whole kanji that contains it.</param>
/// <param name="Display">What it really looks like.</param>
public sealed record KanjiPart(string Key, string Display, int StrokeCount);
