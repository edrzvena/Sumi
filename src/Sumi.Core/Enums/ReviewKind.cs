namespace Sumi.Core.Enums;

public enum ReviewKind
{
    /// <summary>Hafalan: write the character from memory.</summary>
    Write,

    /// <summary>Recognise the character and choose its sound.</summary>
    Read,

    /// <summary>Hear the sound and choose the character. Needs audio.</summary>
    Listen,

    /// <summary>See a word with kanji and choose how it is read.</summary>
    Word,
}
