namespace Sumi.Core.Entities;

/// <summary>A point in the 109 × 109 reference box used by KanjiVG (y grows downward).</summary>
public readonly record struct StrokePoint(double X, double Y);
