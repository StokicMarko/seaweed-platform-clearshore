using System.Net.Http.Json;
using ApiContracts.ChangeRequests;
using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.MyRequests;

public class HttpMyRequestsService(HttpClient http)
    : IMyRequestsReader, IMyMediaRequestWriter
{
    public async Task<List<ChangeRequestDto>> GetManyAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            "api/my-requests",
            cancellationToken);

        await EnsureSuccessAsync(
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

        await EnsureSuccessAsync(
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
            $"api/my-requests/{id}/files/{Uri.EscapeDataString(storedFileName)}").ToString();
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

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        List<string> errors = await ApiErrorReader.ReadAsync(
            response,
            cancellationToken);

        string message = string.Join(" ", errors);

        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(message) ? fallbackMessage : message,
            null,
            response.StatusCode);
    }
}
