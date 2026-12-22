using Sumi.Core.Dtos;

namespace Sumi.Core.Interfaces.Services;

public interface IReviewService
{
    /// <summary>Whether lessons teach this letter or combination.</summary>
    bool IsKnown(string item);

    /// <summary>Decides when each reviewed item should come back.</summary>
    IReadOnlyList<ScheduledReviewDto> Schedule(IReadOnlyList<ReviewResultDto> results);

    /// <summary>What is needed to practise these items; unknown ones are left out.</summary>
    ReviewCardsDto GetCards(IReadOnlyList<string> items);
}
