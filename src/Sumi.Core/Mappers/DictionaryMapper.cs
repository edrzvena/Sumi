using Sumi.Core.Dtos;
using Sumi.Core.Entities;

namespace Sumi.Core.Mappers;

public static class DictionaryMapper
{
    private const int EnglishMeanings = 3;

    /// <summary>The Indonesian meaning, or the main English ones while there is none.</summary>
    public static string? DisplayMeaning(this DictionaryKanji kanji) => kanji.Meaning ?? Join(kanji.MeaningsEn);

    public static WordDto ToDto(this DictionaryWord word) => new(
        word.Written,
        word.Reading,
        word.Meaning ?? Join(word.MeaningsEn) ?? "",
        word.Meaning is not null,
        word.Furigana.ToDtos());

    public static WordDto ToDto(this Word word) =>
        new(word.Written, word.Reading, word.Meaning, true, word.Furigana.ToDtos());

    private static IReadOnlyList<FuriganaPartDto> ToDtos(this IReadOnlyList<FuriganaPart> furigana) =>
        furigana.Select(f => new FuriganaPartDto(f.Text, f.Ruby)).ToList();

    private static string? Join(IReadOnlyList<string> meanings) =>
        meanings.Count == 0 ? null : string.Join(", ", meanings.Take(EnglishMeanings));
}
