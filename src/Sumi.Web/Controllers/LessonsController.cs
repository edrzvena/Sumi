using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Interfaces.Services;

namespace Sumi.Web.Controllers;

public class LessonsController(ILessonService lessons) : Controller
{
    [HttpGet("/lessons")]
    public IActionResult Index() => View(lessons.GetStages());

    [HttpGet("/lessons/{slug}")]
    public IActionResult Lesson(string slug) =>
        lessons.Get(slug) is { } lesson ? View(lesson) : NotFound();

    [HttpGet("/write")]
    public IActionResult Write() => RedirectToAction(nameof(Lesson), new { slug = lessons.GetStages()[0].Lessons[0].Slug });
}
