using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Dtos;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers.Api;

[ApiController]
[Route("api/dictionary")]
public class DictionaryApiController(IDictionaryService dictionary) : ControllerBase
{
    private const int MaxTextLength = 100;
    private const int MaxParts = 30;

    [HttpGet("search")]
    public DictionaryResultsDto Search(
        [FromQuery, Required, MaxLength(MaxTextLength)] string text, [FromQuery, MaxLength(MaxTextLength)] string? reading) =>
        dictionary.Search(text, reading);

    [HttpGet("parts")]
    public PartsResultDto Parts([FromQuery, MinLength(1), MaxLength(MaxParts)] string[] parts) => dictionary.FindByParts(parts);

    [HttpPost("recognize")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public IReadOnlyList<KanjiSummaryDto> Recognize(RecognizeRequest request) => dictionary.Recognize(request.Strokes);
}
