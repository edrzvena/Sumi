using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;

namespace Sumi.Web.ViewModels;

public sealed class RecognizeRequest : IValidatableObject
{
    [Required]
    public StrokePointDto[][] Strokes { get; init; } = null!;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!StrokeLimits.AreValid(Strokes))
            yield return new ValidationResult("Goresan tidak valid.", [nameof(Strokes)]);
    }
}
