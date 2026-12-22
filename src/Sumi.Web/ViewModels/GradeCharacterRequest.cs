using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Web.ViewModels;

public sealed class GradeCharacterRequest : IValidatableObject
{
    [Required]
    public string Character { get; init; } = string.Empty;

    [Required]
    public StrokePointDto[][] Strokes { get; init; } = null!;

    [Required]
    public PracticeMode? Mode { get; init; }

    public Strictness Strictness { get; init; }

    public InputDevice Device { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Strokes.Length == 0 || !StrokeLimits.AreValid(Strokes))
            yield return new ValidationResult("Goresan kosong atau terlalu panjang.", [nameof(Strokes)]);
    }
}
