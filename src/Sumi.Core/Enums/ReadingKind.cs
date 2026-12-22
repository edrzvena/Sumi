namespace Sumi.Core.Enums;

public enum ReadingKind
{
    /// <summary>How kana sounds, in Latin letters.</summary>
    Sound,

    /// <summary>What a kanji means. A kanji on its own is never asked for its sound.</summary>
    Meaning,

    /// <summary>How a whole word is read, in hiragana.</summary>
    Word,

    /// <summary>What a whole word means.</summary>
    Vocabulary,

    /// <summary>What a sentence means.</summary>
    Sentence,
}
