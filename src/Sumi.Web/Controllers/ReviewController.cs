using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Options;

namespace Sumi.Web.Controllers;

public class ReviewController(ReviewOptions options) : Controller
{
    [HttpGet("/review")]
    public IActionResult Index() => View(options.MaxPerSession);
}
