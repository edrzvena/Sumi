using Microsoft.AspNetCore.Mvc;
using Sumi.Web.Filters;

namespace Sumi.Web.Controllers;

[RequiresSampleCollection]
public class SamplesController : Controller
{
    [HttpGet("/uji-coba")]
    public IActionResult Index() => View();
}
