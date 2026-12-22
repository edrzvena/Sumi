using Microsoft.AspNetCore.Mvc;

namespace Sumi.Web.Controllers;

public class DataSourcesController : Controller
{
    [HttpGet("/data-sources")]
    public IActionResult Index() => View();
}
