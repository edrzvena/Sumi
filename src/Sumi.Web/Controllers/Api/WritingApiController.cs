using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Dtos;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers.Api;

[ApiController]
[Route("api/writing")]
public class WritingApiController(IWritingPracticeService practice) : ControllerBase
{
    [HttpPost("check")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public ActionResult<StrokeCheckDto> Check(CheckStrokeRequest request)
    {
        var result = practice.CheckStroke(
            request.Character, request.PreviousStrokes, request.Stroke, request.Strictness, request.Device);
        return result is null ? NotFound() : result;
    }
}
