using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Web.ViewModels;

public sealed class SaveSampleRequest : IValidatableObject
{
    [Required]
    [RegularExpression(WriterCode.Pattern, ErrorMessage = WriterCode.Error)]
    public string Writer { get; init; } = string.Empty;

    [Required]
    public string Character { get; init; } = string.Empty;

    [Required]
    public StrokeStatus? Expected { get; init; }

    public int? TargetStroke { get; init; }

    [Required]
    public StrokePointDto[][] Strokes { get; init; } = null!;

    [Required]
    public InputDevice? Device { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!StrokeLimits.AreValid(Strokes))
            yield return new ValidationResult("Goresan kosong atau terlalu panjang.", [nameof(Strokes)]);
    }
}
