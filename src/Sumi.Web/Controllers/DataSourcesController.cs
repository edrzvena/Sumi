using Microsoft.AspNetCore.Mvc;

namespace Sumi.Web.Controllers;

public class DataSourcesController : Controller
{
    [HttpGet("/sumber-data")]
    public IActionResult Index() => View();
}
