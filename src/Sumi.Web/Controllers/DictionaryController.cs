using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Interfaces.Services;

namespace Sumi.Web.Controllers;

public class DictionaryController(IDictionaryService dictionary) : Controller
{
    [HttpGet("/kanji")]
    public IActionResult Index() => View(dictionary.Parts);

    [HttpGet("/kanji/{character}")]
    public IActionResult Kanji(string character) =>
        dictionary.GetKanji(character) is { } kanji ? View(kanji) : NotFound();

    [HttpGet("/kanji/{character}/write")]
    public IActionResult Write(string character) =>
        dictionary.GetPractice(character) is { } practice ? View("~/Views/Lessons/Lesson.cshtml", practice) : NotFound();
}
