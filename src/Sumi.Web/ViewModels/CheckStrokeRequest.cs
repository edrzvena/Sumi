using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Web.ViewModels;

public sealed class CheckStrokeRequest : IValidatableObject
{
    [Required]
    public string Character { get; init; } = string.Empty;

    [Required]
    public StrokePointDto[][] PreviousStrokes { get; init; } = null!;

    [Required]
    public StrokePointDto[] Stroke { get; init; } = null!;

    [Required]
    public PracticeMode? Mode { get; init; }

    public Strictness Strictness { get; init; }

    public InputDevice Device { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!StrokeLimits.IsValid(Stroke))
            yield return new ValidationResult("Goresan kosong atau terlalu panjang.", [nameof(Stroke)]);
        if (!StrokeLimits.AreValid(PreviousStrokes))
            yield return new ValidationResult("Goresan sebelumnya tidak valid.", [nameof(PreviousStrokes)]);
    }
}
