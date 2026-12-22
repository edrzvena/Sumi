using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers;

public class WritingController(IWritingPracticeService practice) : Controller
{
    // The first character every new user writes.
    private const string FirstCharacter = "あ";
    private const string FirstCharacterSound = "a";

    [HttpGet("/tulis")]
    public IActionResult Index()
    {
        var character = practice.GetCharacter(FirstCharacter);
        return character is null
            ? NotFound()
            : View(new WritingPageViewModel(character.Character, FirstCharacterSound, character.StrokeCount));
    }
}
