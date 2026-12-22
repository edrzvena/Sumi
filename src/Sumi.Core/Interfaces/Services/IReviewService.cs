using Sumi.Core.Dtos;
using Sumi.Core.Enums;

namespace Sumi.Core.Interfaces.Services;

public interface IReviewService
{
    /// <summary>Whether lessons teach this item: a word for <see cref="ReviewKind.Word"/>, otherwise a character or combination.</summary>
    bool IsKnown(string item, ReviewKind kind);

    /// <summary>Decides when each reviewed item should come back.</summary>
    IReadOnlyList<ScheduledReviewDto> Schedule(IReadOnlyList<ReviewResultDto> results);

    /// <summary>What is needed to practise these items; unknown ones are left out.</summary>
    ReviewCardsDto GetCards(IReadOnlyList<string> items, IReadOnlyList<string> words);
}
