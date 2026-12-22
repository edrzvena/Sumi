using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Web.ViewModels;

public sealed class CheckStrokeRequest : IValidatableObject
{
    private const int MaxPointsPerStroke = 5000;
    private const int MaxStrokes = 50;

    [Required]
    public string Character { get; init; } = string.Empty;

    [Required]
    public StrokePointDto[][] PreviousStrokes { get; init; } = null!;

    [Required]
    public StrokePointDto[] Stroke { get; init; } = null!;

    public Strictness Strictness { get; init; }

    public InputDevice Device { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsValidStroke(Stroke))
            yield return new ValidationResult("Goresan kosong atau terlalu panjang.", [nameof(Stroke)]);
        if (PreviousStrokes.Length > MaxStrokes || !PreviousStrokes.All(IsValidStroke))
            yield return new ValidationResult("Goresan sebelumnya tidak valid.", [nameof(PreviousStrokes)]);
    }

    private static bool IsValidStroke(StrokePointDto[]? stroke) =>
        stroke is { Length: > 0 and <= MaxPointsPerStroke };
}
