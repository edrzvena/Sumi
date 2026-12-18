using Sumi.Core.Enums;

namespace Sumi.Core.Entities;

/// <summary>A writable character with its reference strokes in stroke order.</summary>
public sealed class Character
{
    public required string Char { get; init; }

    /// <summary>Unicode code point as five hex digits, e.g. <c>03042</c>.</summary>
    public required string Codepoint { get; init; }

    public required Script Script { get; init; }

    /// <summary>Strokes in writing order; each stroke runs from its start point to its end point.</summary>
    public required IReadOnlyList<IReadOnlyList<StrokePoint>> Strokes { get; init; }

    /// <summary>True when the printed glyph looks different from the handwritten form.</summary>
    public bool PrintDiffers { get; init; }

    public string? PrintNote { get; init; }

    /// <summary>Alternative handwritten forms that are also accepted as correct.</summary>
    public IReadOnlyList<StrokeVariant> Variants { get; init; } = [];

    public int StrokeCount => Strokes.Count;
}
