namespace Sumi.Core.Entities;

public sealed class StrokeVariant
{
    public required int VariantId { get; init; }

    public required IReadOnlyList<IReadOnlyList<StrokePoint>> Strokes { get; init; }

    public string? Note { get; init; }
}
