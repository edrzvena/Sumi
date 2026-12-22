using Sumi.Core.Entities;

namespace Sumi.Core.Interfaces.Repositories;

public interface IDictionaryRepository
{
    /// <summary>Every kanji, the most used first.</summary>
    IReadOnlyList<DictionaryKanji> Kanji { get; }

    /// <summary>Common words written with kanji, the most common first.</summary>
    IReadOnlyList<DictionaryWord> Words { get; }

    /// <summary>In order of stroke count.</summary>
    IReadOnlyList<KanjiPart> Parts { get; }

    DictionaryKanji? FindKanji(string character);

    /// <summary>Words that contain the kanji, the most common first.</summary>
    IReadOnlyList<DictionaryWord> WordsWith(string character);
}
