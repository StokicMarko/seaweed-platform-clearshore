using ApiContracts.ChangeRequests;
using ApiContracts.Country;
using Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using RepositoryContracts;
using Services;
using WebApi.Mappers;
using WebApi.Requests;

namespace WebApi.Controllers;

/// Tier 2, REST entry point of Manage countries (UC06). receive calls hand to service.
/// Countries are edit only: no add, no delete.
[ApiController]
[Route("api/countries")]
public class CountriesController(
    ICountryRepository countryRepository,
    IFileRepository fileRepository,
    ICountryChangeService changeService) : ControllerBase
{
    // The photo is stored with its extension, so the content type is read from it.
    private static readonly FileExtensionContentTypeProvider ContentTypes = new(); //ready made class

    // Published countries, with the on-the-map flag.
    [HttpGet]
    public async Task<ActionResult<List<CountryDto>>> GetMany()
    {
        List<CountryDeployment> countries = await countryRepository.GetManyAsync();
        return countries.Select(DtoMapper.ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CountryDto>> GetSingle([FromRoute] int id)
    {
        CountryDeployment country = await countryRepository.GetSingleAsync(id);
        return DtoMapper.ToDto(country);
    }

    // The published photo of one country.
    [HttpGet("{id:int}/photo")]
    public async Task GetPhoto([FromRoute] int id)
    {
        CountryDeployment country = await countryRepository.GetSingleAsync(id);
        if (country.PhotoStoredFileName is null)
        {
            throw new NotFoundException("This country has no photo.");
        }

        Response.ContentType = ContentTypes.TryGetContentType(country.PhotoStoredFileName, out string? contentType)
            ? contentType
            : "application/octet-stream"; //standard content type :some file, unknown type
        await fileRepository.CopyToAsync(country.PhotoStoredFileName, Response.Body, HttpContext.RequestAborted);
    }

    // Asked before the edit form opens: 404 when missing, 409 when the country already has an open request.
    [HttpGet("{id:int}/change-availability")]
    public async Task<IActionResult> CheckChangeAvailability([FromRoute] int id)
    {
        await changeService.EnsureCanChangeAsync(id);
        return Ok();
    }

    // UC06: propose new figures, photo and info text. Nothing changes until the Main Admin approves, so 202 Accepted :) (good for documentation)
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")] //format that can carry text fields and a file in one request.
    public async Task<ActionResult<ChangeRequestDto>> Update(
        [FromRoute] int id, [FromForm] UpdateCountryForm form, CancellationToken cancellationToken)
    {
        Stream? content = form.Photo?.OpenReadStream();
        try
        {
            ChangeRequest request = await changeService.SubmitUpdateAsync(
                id, UpdateCountryMapper.ToCommand(form, content), cancellationToken);
            return Accepted(DtoMapper.ToDto(request));
        }
        finally
        {
            if (content is not null)
            {
                await content.DisposeAsync();
            }
        }
    }
    
    // Which countries have an open request (pending or returned). list uses it to show and block Edit.
    [HttpGet("open-requests")]
    public async Task<ActionResult<List<OpenRequestDto>>> GetOpenRequests()
    {
        List<ChangeRequest> requests = await changeService.GetOpenRequestsAsync();
        return requests.Select(DtoMapper.ToOpenRequestDto).ToList();
    }
}