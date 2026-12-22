using Microsoft.AspNetCore.Mvc;
using Sumi.Web.Filters;

namespace Sumi.Web.Controllers;

[RequiresSampleCollection]
public class SamplesController : Controller
{
    [HttpGet("/samples")]
    public IActionResult Index() => View();
}
