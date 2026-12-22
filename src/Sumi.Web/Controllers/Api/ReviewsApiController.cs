using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Dtos;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers.Api;

[ApiController]
[Route("api/reviews")]
public class ReviewsApiController(IReviewService reviews) : ControllerBase
{
    private const int MaxItems = 100;

    [HttpPost]
    public ActionResult<IReadOnlyList<ScheduledReviewDto>> Schedule(
        [MinLength(1), MaxLength(MaxItems)] ReviewResultRequest[] results)
    {
        if (!results.All(r => reviews.IsKnown(r.Item, r.Kind!.Value)))
            return BadRequest();
        return Ok(reviews.Schedule(results.Select(r => r.ToDto()).ToList()));
    }

    [HttpGet("cards")]
    public ReviewCardsDto Cards(
        [FromQuery, MaxLength(MaxItems)] string[] items,
        [FromQuery, MaxLength(MaxItems)] string[] words,
        [FromQuery, MaxLength(MaxItems)] string[] vocabulary) =>
        reviews.GetCards(items, words, vocabulary);
}
