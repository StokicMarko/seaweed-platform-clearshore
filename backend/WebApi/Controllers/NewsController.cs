using ApiContracts.ChangeRequests;
using ApiContracts.News;
using Entities;
using Microsoft.AspNetCore.Mvc;
using RepositoryContracts;
using Services;
using WebApi.Filters;
using WebApi.Mappers;
using WebApi.Requests;

namespace WebApi.Controllers;

[ApiController]
[Route("api/news")]
public class NewsController(
    INewsRepository newsRepository,
    IFileRepository fileRepository,
    INewsSubmissionService submissionService,
    INewsChangeService changeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<NewsDto>>> GetMany()
    {
        List<NewsItem> news = await newsRepository.GetManyAsync();
        return news.Select(DtoMapper.ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<NewsDto>> GetSingle([FromRoute] int id)
    {
        NewsItem news = await newsRepository.GetSingleAsync(id);
        return DtoMapper.ToDto(news);
    }

    // The file behind NewsFileDto.FileUrl. Only a file that belongs to this news item can be read.
    [HttpGet("{id:int}/files/{storedFileName}")]
    public async Task GetFile([FromRoute] int id, [FromRoute] string storedFileName)
    {
        NewsItem news = await newsRepository.GetSingleAsync(id);
        MediaFile file = news.Files.FirstOrDefault(file => file.StoredFileName == storedFileName)
                         ?? throw new NotFoundException("File not found.");

        Response.ContentType = file.ContentType;
        await fileRepository.CopyToAsync(file.StoredFileName, Response.Body, HttpContext.RequestAborted);
    }

    // UC01: propose a news item. Nothing is published until the Main Admin approves, so 202 Accepted.
    // Only the news endpoints that take files accept a request big enough for several files.
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(NewsRequestSizeLimitFilter))]
    public async Task<ActionResult<ChangeRequestDto>> Add(
        [FromForm] AddNewsForm form, CancellationToken cancellationToken)
    {
        List<Stream> streams = [];
        try
        {
            streams.AddRange(form.Files.Select(file => file.OpenReadStream()));

            ChangeRequest request = await submissionService.SubmitAsync(
                AddNewsMapper.ToCommand(form, streams), cancellationToken);

            return Accepted(DtoMapper.ToDto(request));
        }
        finally
        {
            await DisposeAllAsync(streams);
        }
    }

    // UC02: 200 when the item can be edited or deleted, 404 when it does not exist, 409 when a request is open.
    [HttpGet("{id:int}/change-availability")]
    public async Task<IActionResult> CheckChangeAvailability([FromRoute] int id)
    {
        await changeService.EnsureCanChangeAsync(id);
        return Ok();
    }

    // UC02 edit: Files = new uploads, KeptFiles = stored names of the current files to keep.
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    [ServiceFilter(typeof(NewsRequestSizeLimitFilter))]
    public async Task<ActionResult<ChangeRequestDto>> Update(
        [FromRoute] int id, [FromForm] UpdateNewsForm form, CancellationToken cancellationToken)
    {
        List<Stream> streams = [];
        try
        {
            streams.AddRange(form.Files.Select(file => file.OpenReadStream()));

            ChangeRequest request = await changeService.SubmitUpdateAsync(
                id, UpdateNewsMapper.ToCommand(form, streams), cancellationToken);

            return Accepted(DtoMapper.ToDto(request));
        }
        finally
        {
            await DisposeAllAsync(streams);
        }
    }

    // UC02 delete.
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ChangeRequestDto>> Delete([FromRoute] int id)
    {
        ChangeRequest request = await changeService.SubmitDeleteAsync(id);
        return Accepted(DtoMapper.ToDto(request));
    }

    // Which news items have an open request (pending or returned). Same shape as media.
    [HttpGet("open-requests")]
    public async Task<ActionResult<List<OpenRequestDto>>> GetOpenRequests()
    {
        List<ChangeRequest> requests = await changeService.GetOpenRequestsAsync();
        return requests.Select(DtoMapper.ToOpenRequestDto).ToList();
    }

    private static async Task DisposeAllAsync(IEnumerable<Stream> streams)
    {
        foreach (Stream stream in streams)
        {
            await stream.DisposeAsync();
        }
    }
}