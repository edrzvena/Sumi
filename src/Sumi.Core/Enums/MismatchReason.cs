namespace Sumi.Core.Enums;

/// <summary>Main cause of a <see cref="StrokeStatus.ShapeMismatch"/>.</summary>
public enum MismatchReason
{
    StartPosition,
    EndPosition,
    Length,
    Shape,
}
