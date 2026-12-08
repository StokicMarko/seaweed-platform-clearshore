using ApiContracts.ChangeRequests;
using Entities;
using Microsoft.AspNetCore.Mvc;
using Services;
using WebApi.Mappers;
using WebApi.Requests;
using WebApi.Filters;

namespace WebApi.Controllers;

// REST API for My requests, called by the Blazor dashboard. | Controller has no business rules: receives the HTTP call -> asks the servicev &returns DTOs.
// The entity itself is not sent to the dashboard. (possible example for report) | uses the same DTOs and DtoMapper methods as the admin API 
[ApiController]
[Route("api/my-requests")]
public class MyRequestsController(
    IMyRequestsService myRequestsService,
    IMediaResubmitService resubmitService,
    INewsResubmitService newsResubmitService,
    ICountryResubmitService countryResubmitService) : ControllerBase
{
    // GET api/my-requests : my list
    [HttpGet]
    public async Task<ActionResult<List<ChangeRequestDto>>> GetMany()
    {
        List<ChangeRequest> requests = await myRequestsService.GetManyAsync();
        return requests.Select(DtoMapper.ToDto).ToList();
    }

    // GET api/my-requests/5 : one request with its proposed data (payload)
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ChangeRequestDetailDto>> GetSingle([FromRoute] int id)
    {
        ChangeRequest request = await myRequestsService.GetSingleAsync(id);
        return DtoMapper.ToDetailDto(request);
    }

    // GET api/my-requests/5/files/abc.png : file preview, sent as a stream
    [HttpGet("{id:int}/files/{storedFileName}")]
    public async Task GetFile([FromRoute] int id, [FromRoute] string storedFileName)
    {
        // The checks run first and give the content type for the response.
        RequestFile file = await myRequestsService.GetFileAsync(id, storedFileName);
        Response.ContentType = file.ContentType;

        // RequestAborted stops the copy if the browser cancels the request.
        await myRequestsService.CopyFileToAsync(id, storedFileName, Response.Body, HttpContext.RequestAborted);
    }
    
    // PUT api/my-requests/5/media : fix and resubmit a returned media request.
    // form and mapper as Edit media --> dashboard can build the request the same way.
    [HttpPut("{id:int}/media")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ChangeRequestDto>> ResubmitMedia(
        [FromRoute] int id, [FromForm] UpdateMediaForm form, CancellationToken cancellationToken)
    {
        // "await using" closes the stream afterwards/ file null
        await using Stream? content = form.File?.OpenReadStream();

        ChangeRequest request = await resubmitService.ResubmitAsync(
            id, UpdateMediaMapper.ToCommand(form, content), cancellationToken);

        // 202 Accepted: saved, but still waiting for the Main Admin.
        return Accepted(DtoMapper.ToDto(request));
    }
    
    // PUT api/my-requests/5/news : fix and resubmit a returned news request.
    // Same form as Edit news: Files = new uploads, KeptFiles = files of this request to keep.
    [HttpPut("{id:int}/news")]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(NewsRequestSizeLimitFilter))]
    public async Task<ActionResult<ChangeRequestDto>> ResubmitNews(
        [FromRoute] int id, [FromForm] UpdateNewsForm form, CancellationToken cancellationToken)
    {
        List<Stream> streams = [];
        try
        {
            streams.AddRange(form.Files.Select(file => file.OpenReadStream()));

            ChangeRequest request = await newsResubmitService.ResubmitAsync(
                id, UpdateNewsMapper.ToCommand(form, streams), cancellationToken);

            return Accepted(DtoMapper.ToDto(request));
        }
        finally
        {
            await streams.DisposeAllAsync();
        }
    }

    // PUT api/my-requests/5/country : fix and resubmit a returned country request.
    // Form and mapper are the same as Edit country :), so the dashboard builds the request the same way.
    [HttpPut("{id:int}/country")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ChangeRequestDto>> ResubmitCountry(
        [FromRoute] int id, [FromForm] UpdateCountryForm form, CancellationToken cancellationToken)
    {
        // "await using" closes the stream afterwards (null when no photo was sent).
        await using Stream? content = form.Photo?.OpenReadStream();

        ChangeRequest request = await countryResubmitService.ResubmitAsync(
            id, UpdateCountryMapper.ToCommand(form, content), cancellationToken);

        // 202 Accepted: saved, but still waiting for the Main Admin.
        return Accepted(DtoMapper.ToDto(request));
    }

}