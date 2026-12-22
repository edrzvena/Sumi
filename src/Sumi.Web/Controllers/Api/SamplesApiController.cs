using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Sumi.Core.Dtos;
using Sumi.Core.Interfaces.Services;
using Sumi.Web.Filters;
using Sumi.Web.ViewModels;

namespace Sumi.Web.Controllers.Api;

[ApiController]
[RequiresSampleCollection]
[Route("api/samples")]
public class SamplesApiController(ISampleCollectionService samples) : ControllerBase
{
    [HttpGet]
    public Task<SampleProgressDto> Progress(
        [Required, RegularExpression(WriterCode.Pattern, ErrorMessage = WriterCode.Error)] string writer) =>
        samples.GetProgressAsync(writer);

    [HttpPost]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<SampleProgressDto>> Save(SaveSampleRequest request)
    {
        var progress = await samples.SaveAsync(
            request.Writer,
            request.Character,
            request.Expected!.Value,
            request.TargetStroke,
            request.Strokes,
            request.Device!.Value);
        return progress is null ? BadRequest() : progress;
    }
}
