using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Interfaces.Services;

namespace Sumi.Web.Controllers;

public class GuidesController(IReviewService reviews) : Controller
{
    [HttpGet("/intro")]
    public IActionResult Intro() => View(reviews.GetCards(["あ"], [], []).Cards[0]);

    [HttpGet("/typing")]
    public IActionResult Typing() => View();
}
