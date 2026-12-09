using System.Net.Http.Json;
using ApiContracts.ChangeRequests;
using Dashboard.Models;
using Dashboard.Services;
using Dashboard.Services.Countries;
using Dashboard.Services.Media;
using Dashboard.Services.News;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.MyRequests;

public class HttpMyRequestsService(HttpClient http)
    : IMyRequestsReader, IMyMediaRequestWriter, IMyNewsRequestWriter, IMyCountryRequestWriter
{
    public async Task<List<ChangeRequestDto>> GetManyAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            "api/my-requests",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "Your requests could not be loaded.",
            cancellationToken);

        return await response.Content
            .ReadFromJsonAsync<List<ChangeRequestDto>>(
                cancellationToken: cancellationToken) ?? new();
    }

    public async Task<ChangeRequestDetailDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"api/my-requests/{id}",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The request could not be loaded.",
            cancellationToken);

        ChangeRequestDetailDto? request = await response.Content
            .ReadFromJsonAsync<ChangeRequestDetailDto>(
                cancellationToken: cancellationToken);

        return request ?? throw new InvalidOperationException(
            "The server returned an empty request response.");
    }

    public string GetFileUrl(int id, string storedFileName)
    {
        return new Uri(
            http.BaseAddress!,
            $"api/my-requests/{id}/files/{Uri.EscapeDataString(storedFileName)}")
            .ToString();
    }

    public async Task<MediaSubmissionResult> ResubmitAsync(
        int id,
        MediaFormData form,
        IBrowserFile? file,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        await using Stream? stream = file?.OpenReadStream(
            maximumFileBytes,
            cancellationToken);

        using MultipartFormDataContent multipart =
            MediaRequestBuilder.Build(form, file, stream);

        using HttpResponseMessage response = await http.PutAsync(
            $"api/my-requests/{id}/media",
            multipart,
            cancellationToken);

        return await SubmissionResponseReader.ReadAsync(
            response,
            cancellationToken);
    }

    public Task<MediaSubmissionResult> ResubmitNewsAsync(
        int id,
        NewsFormData form,
        IReadOnlyList<string> keptFiles,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        return NewsUploadSender.SendAsync(
            http,
            HttpMethod.Put,
            $"api/my-requests/{id}/news",
            form,
            keptFiles,
            files,
            maximumFileBytes,
            cancellationToken);
    }

    public async Task<MediaSubmissionResult> ResubmitCountryAsync(
        int id,
        CountryFormData form,
        bool keepPhoto,
        IBrowserFile? photo,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        await using Stream? stream = photo?.OpenReadStream(
            maximumFileBytes,
            cancellationToken);

        using MultipartFormDataContent multipart =
            CountryRequestBuilder.Build(form, keepPhoto, photo, stream);

        using HttpResponseMessage response = await http.PutAsync(
            $"api/my-requests/{id}/country",
            multipart,
            cancellationToken);

        return await SubmissionResponseReader.ReadAsync(
            response,
            cancellationToken);
    }
}