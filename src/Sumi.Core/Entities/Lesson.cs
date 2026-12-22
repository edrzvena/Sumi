using Sumi.Core.Enums;

namespace Sumi.Core.Entities;

/// <summary>A small group of characters to write, closed by a reading quiz.</summary>
public sealed class Lesson
{
    public required string Slug { get; init; }

    public required string Title { get; init; }

    /// <summary>The <see cref="Entities.Stage.Order"/> of the stage it belongs to.</summary>
    public required int Stage { get; init; }

    public required ContentStatus Status { get; init; }

    /// <summary>Characters to write; empty for lessons that only practise reading.</summary>
    public required IReadOnlyList<Reading> Letters { get; init; }

    public required IReadOnlyList<Reading> Quiz { get; init; }
}

/// <summary>Japanese text and how it is read, in Latin letters.</summary>
public sealed record Reading(string Text, string Sound);
