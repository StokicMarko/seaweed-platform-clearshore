using System.Text.Json;
using ApiContracts;
using ApiContracts.Technology;
using ApiContracts.Media;
using ApiContracts.News;
using Entities;
using ApiContracts.ChangeRequests;
using ApiContracts.Country;
using ApiContracts.Reference;
using ApiContracts.Users;
using Services;

namespace WebApi.Mappers;

public static class DtoMapper //translator for Tier 2 to Tier 1
{
    public static MediaDto ToDto(Media media) => new()
    {
        Id = media.Id,
        Technologies = media.Technologies.Select(ToDto).ToList(),
        MediaType = media.MediaType.ToString(),
        Title = ToDto(media.Title),
        Description = media.Description is null ? null : ToDto(media.Description),
        FileName = media.OriginalFileName,
        ContentType = media.ContentType,
        FileUrl = $"/api/media/{media.Id}/file",
        PublishedAt = media.PublishedAt
    };
        /// Reference total -> totals page.
        public static ReferenceTotalDto ToDto(ReferenceTotal total) => new()
        {
            TotalKm = total.TotalKm,
            YearsOfExperience = total.YearsOfExperience
        };

    public static TechnologyDto ToDto(Technology technology) => new()
    {
        Type = technology.Type
    };

    public static LocalizedTextDto ToDto(LocalizedText text) => new(text.En, text.Es, text.Fr);

    /// A published news item. Each file gets a URL that the news controller can serve.
    public static NewsDto ToDto(NewsItem news) => new()
    {
        Id = news.Id,
        Title = ToDto(news.Title),
        Text = ToDto(news.Text),
        Files = news.Files.Select(file => ToDto(news.Id, file)).ToList(),
        PublishedAt = news.PublishedAt,
        UpdatedAt = news.UpdatedAt
    };

    private static NewsFileDto ToDto(int newsId, MediaFile file) => new()
    {
        StoredFileName = file.StoredFileName,
        FileName = file.OriginalFileName,
        ContentType = file.ContentType,
        FileUrl = $"/api/news/{newsId}/files/{Uri.EscapeDataString(file.StoredFileName)}"
    };

    /// Turns a change request into the DTO the dashboard receives. The enums are sent as text.
    public static ChangeRequestDto ToDto(ChangeRequest request) => new()
    {
        Id = request.Id,
        TargetType = request.TargetType.ToString(),
        Type = request.Type.ToString(),
        TargetId = request.TargetId,
        Status = request.Status.ToString(),
        RequestedBy = request.RequestedBy,
        CreatedAt = request.CreatedAt
    };

    /// Same as above plus the proposed data - for Admin preview.
    /// The payload is stored as JSON text, so it is passed on as JSON (works for any target type).
    public static ChangeRequestDetailDto ToDetailDto(ChangeRequest request) => new()
    {
        Id = request.Id,
        TargetType = request.TargetType.ToString(),
        Type = request.Type.ToString(),
        TargetId = request.TargetId,
        Status = request.Status.ToString(),
        RequestedBy = request.RequestedBy,
        CreatedAt = request.CreatedAt,
        Payload = string.IsNullOrWhiteSpace(request.PayloadJson)
            ? null                                                       // a Delete may have no payload
            : JsonSerializer.Deserialize<JsonElement>(request.PayloadJson)   // text -> JSON element
    };

    /// For the staff list: which item (media or news) has an open request and in what state. Nothing else is passed on.
    public static OpenRequestDto ToOpenRequestDto(ChangeRequest request) => new()
    {
        ItemId = request.TargetId!.Value,   // never null here: the guard only returns requests that point at an item
        RequestId = request.Id,
        RequestedBy = request.RequestedBy,
        Status = request.Status.ToString()
    };
    
    
    /// Country ->  Manage countries list. Photo is sent as an address, never as the stored name.
    public static CountryDto ToDto(CountryDeployment country) => new()
    {
        Id = country.Id,
        CountryCode = country.CountryCode,
        Name = ToDto(country.Name),
        KilometersOfMesh = country.KilometersOfMesh,
        NumberOfDevices = country.NumberOfDevices,
        IsOnMap = country.IsOnMap,
        PhotoUrl = country.PhotoStoredFileName is null ? null : $"/api/countries/{country.Id}/photo",
        Info = ToDto(country.Info)

    };

    public static UserDto ToDto(ConfiguredUser user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Role = user.Role.ToString()
    };
    
   
}