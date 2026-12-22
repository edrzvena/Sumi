namespace Sumi.Core.Entities;

/// <summary>What there is to know about a taught kanji besides its strokes.</summary>
public sealed class Kanji
{
    public required string Char { get; init; }

    /// <summary>In Indonesian.</summary>
    public required string Meaning { get; init; }

    /// <summary>Common words that contain it; its readings are only taught through these.</summary>
    public required IReadOnlyList<DictionaryWord> Words { get; init; }
}

/// <param name="Ruby">The hiragana above the text, or null when the text is already kana.</param>
public sealed record FuriganaPart(string Text, string? Ruby);
