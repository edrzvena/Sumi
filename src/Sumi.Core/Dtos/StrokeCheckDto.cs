using Sumi.Core.Enums;

namespace Sumi.Core.Dtos;

/// <param name="Message">What went wrong, in Indonesian; null when the stroke is correct.</param>
/// <param name="IsComplete">True when this stroke correctly finished the character.</param>
public sealed record StrokeCheckDto(StrokeStatus Status, string? Message, bool IsComplete);
