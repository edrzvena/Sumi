using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Interfaces.Services;

namespace Sumi.Web.Controllers;

public class LessonsController(ILessonService lessons) : Controller
{
    [HttpGet("/belajar")]
    public IActionResult Index() => View(lessons.GetAll());

    [HttpGet("/belajar/{slug}")]
    public IActionResult Lesson(string slug) =>
        lessons.Get(slug) is { } lesson ? View(lesson) : NotFound();

    [HttpGet("/tulis")]
    public IActionResult Write() => RedirectToAction(nameof(Lesson), new { slug = lessons.GetAll()[0].Slug });
}
