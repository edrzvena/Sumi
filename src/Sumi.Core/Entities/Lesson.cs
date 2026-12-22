using Sumi.Core.Enums;

namespace Sumi.Core.Entities;

/// <summary>A small group of characters to write, closed by a quiz.</summary>
public sealed class Lesson
{
    public required string Slug { get; init; }

    /// <summary>The <see cref="Entities.Stage.Order"/> of the stage it belongs to.</summary>
    public required int Stage { get; init; }

    /// <summary>Estimated JLPT level of kanji lessons, from 5 (easiest) to 1; null for kana.</summary>
    public int? Level { get; init; }

    public required ContentStatus Status { get; init; }

    /// <summary>Characters to write; empty for lessons that only practise reading.</summary>
    public required IReadOnlyList<Reading> Letters { get; init; }

    public required IReadOnlyList<Reading> Quiz { get; init; }
}

/// <summary>Japanese text and what the learner has to know about it.</summary>
/// <param name="Sound">The answer: Latin letters for kana, the meaning for a kanji, hiragana for a word.</param>
/// <param name="Meaning">What a word means, in Indonesian; null for the other kinds.</param>
public sealed record Reading(string Text, string Sound, ReadingKind Kind = ReadingKind.Sound, string? Meaning = null);
