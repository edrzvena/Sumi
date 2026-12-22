using System.ComponentModel.DataAnnotations;
using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Web.ViewModels;

public sealed class ReviewResultRequest : IValidatableObject
{
    [Required]
    public string Item { get; init; } = string.Empty;

    [Required]
    public ReviewKind? Kind { get; init; }

    public MemoryDto? Memory { get; init; }

    [Required]
    public bool? Passed { get; init; }

    public bool HadMistake { get; init; }

    public double? Seconds { get; init; }

    public ReviewResultDto ToDto() => new(Item, Kind!.Value, Memory, Passed!.Value, HadMistake, Seconds);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Memory is not null and not { Stability: > 0 and <= 36500, Difficulty: >= 1 and <= 10 })
            yield return new ValidationResult("Data ulangan tidak masuk akal.", [nameof(Memory)]);
    }
}
