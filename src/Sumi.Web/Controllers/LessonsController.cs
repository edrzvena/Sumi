using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Helpers;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers;

public partial class LessonsController(ILessonService lessons, IVocabularyService vocabulary) : Controller
{
    /// <param name="level">n5 to n1; the easiest one when left out.</param>
    [HttpGet("/lessons")]
    public IActionResult Index(string? level)
    {
        if (level is not null && !LevelPattern().IsMatch(level))
            return NotFound();
        var number = level is null ? JlptLevel.Easiest : level[1] - '0';
        return View(new LessonListViewModel(lessons.GetStages(number), number, vocabulary.GetTopics(number)));
    }

    [HttpGet("/lessons/{slug}")]
    public IActionResult Lesson(string slug) =>
        lessons.Get(slug) is { } lesson ? View(lesson) : NotFound();

    [HttpGet("/words/{slug}")]
    public IActionResult Words(string slug) =>
        vocabulary.Get(slug) is { } lesson ? View(lesson) : NotFound();

    [HttpGet("/write")]
    public IActionResult Write() =>
        RedirectToAction(nameof(Lesson), new { slug = lessons.GetStages(JlptLevel.Easiest)[0].Lessons[0].Slug });

    [GeneratedRegex(@"^n[1-5]\z")]
    private static partial Regex LevelPattern();
}
