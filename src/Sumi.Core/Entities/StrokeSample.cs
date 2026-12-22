using Sumi.Core.Enums;

namespace Sumi.Core.Entities;

/// <summary>Handwriting made on instruction, so the right verdict is known in advance.</summary>
public sealed class StrokeSample
{
    public long Id { get; init; }

    /// <summary>A code such as <c>A1</c>, never a real name.</summary>
    public required string Writer { get; init; }

    public required string Char { get; init; }

    public required StrokeStatus Expected { get; init; }

    /// <summary>
    /// Zero-based stroke that is wrong on purpose; null when everything is correct.
    /// For <see cref="StrokeStatus.WrongOrder"/> it traded places with the stroke after it.
    /// </summary>
    public int? TargetStroke { get; init; }

    public required InputDevice InputDevice { get; init; }

    public required IReadOnlyList<IReadOnlyList<StrokePoint>> RawStrokes { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
