using System.Net.Http.Json;
using ApiContracts.Media;
using Dashboard.Services;

namespace Dashboard.Services.Media;

public sealed class HttpMediaChangeReader(HttpClient http)
    : IMediaChangeReader
{
    public async Task<List<OpenMediaRequestDto>> GetOpenRequestsAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            "api/media/open-requests",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The request status could not be checked. Please try again.",
            cancellationToken);

        List<OpenMediaRequestDto>? requests = await response.Content
            .ReadFromJsonAsync<List<OpenMediaRequestDto>>(
                cancellationToken: cancellationToken);

        return requests ?? throw new InvalidOperationException(
            "The open-request response was empty.");
    }

    public async Task EnsureCanChangeAsync(
        int mediaId,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"api/media/{mediaId}/change-availability",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The request status could not be checked. Please try again.",
            cancellationToken);
    }
}