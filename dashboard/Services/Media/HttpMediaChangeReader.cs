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

        await EnsureSuccessAsync(response, cancellationToken);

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

        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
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

        if (string.IsNullOrWhiteSpace(message))
        {
            message =
                "The request status could not be checked. Please try again.";
        }

        throw new HttpRequestException(
            message,
            null,
            response.StatusCode);
    }
}