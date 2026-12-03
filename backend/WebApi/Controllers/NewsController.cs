using ApiContracts.ChangeRequests;
using Entities;
using Microsoft.AspNetCore.Mvc;
using Services;
using WebApi.Filters;
using WebApi.Mappers;
using WebApi.Requests;

namespace WebApi.Controllers;

[ApiController]
[Route("api/news")]
public class NewsController(INewsSubmissionService submissionService) : ControllerBase
{
    // UC01: propose a news item. Nothing is published until the Main Admin approves, so 202 Accepted.
    // Only this endpoint accepts a request big enough for several files.
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(NewsRequestSizeLimitFilter))]
    public async Task<ActionResult<ChangeRequestDto>> Add(
        [FromForm] AddNewsForm form, CancellationToken cancellationToken)
    {
        List<Stream> streams = [];
        try
        {
            foreach (IFormFile file in form.Files)
            {
                streams.Add(file.OpenReadStream());
            }

            ChangeRequest request = await submissionService.SubmitAsync(
                AddNewsMapper.ToCommand(form, streams), cancellationToken);

            return Accepted(DtoMapper.ToDto(request));
        }
        finally
        {
            foreach (Stream stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }
}