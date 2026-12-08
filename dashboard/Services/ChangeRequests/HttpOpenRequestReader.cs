using System.Net.Http.Json;
using ApiContracts.ChangeRequests;

namespace Dashboard.Services.ChangeRequests;

public sealed class HttpOpenRequestReader(HttpClient http)
    : IOpenRequestReader
{
    public async Task<List<OpenRequestDto>> GetOpenRequestsAsync(
        string basePath,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"{basePath}/open-requests",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The request status could not be checked. Please try again.",
            cancellationToken);

        List<OpenRequestDto>? requests = await response.Content
            .ReadFromJsonAsync<List<OpenRequestDto>>(
                cancellationToken: cancellationToken);

        if (requests is null)
        {
            throw new InvalidOperationException(
                "The open-request response was empty.");
        }

        if (requests.Any(request =>
                request.ItemId <= 0 ||
                !IsOpenStatus(request.Status)))
        {
            throw new InvalidOperationException(
                "The open-request response contains invalid data.");
        }

        return requests;
    }

    public async Task EnsureCanChangeAsync(
        string basePath,
        int itemId,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"{basePath}/{itemId}/change-availability",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The request status could not be checked. Please try again.",
            cancellationToken);
    }

    private static bool IsOpenStatus(string? status)
    {
        return string.Equals(
                   status,
                   "Pending",
                   StringComparison.OrdinalIgnoreCase) ||
               string.Equals(
                   status,
                   "Returned",
                   StringComparison.OrdinalIgnoreCase);
    }
}
