using System.Net.Http.Json;
using ApiContracts.Reference;
using Dashboard.Services.Media;

namespace Dashboard.Services.Reference;

public sealed class HttpReferenceService(HttpClient http) : IReferenceReader, IReferenceWriter
{
    public async Task<ReferenceTotalDto> GetTotalAsync(CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync("api/reference/total", cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response, "The reference total could not be loaded. Please try again.", cancellationToken);

        ReferenceTotalDto? total = await response.Content
            .ReadFromJsonAsync<ReferenceTotalDto>(cancellationToken: cancellationToken);

        return total ?? throw new InvalidOperationException("The server returned an empty reference total.");
    }

    public async Task<MediaSubmissionResult> SubmitAdjustmentAsync(
        string direction, decimal kilometers, CancellationToken cancellationToken = default)
    {
        ReferenceAdjustmentRequestDto request = new() { Direction = direction, Kilometers = kilometers };

        using HttpResponseMessage response = await http.PostAsJsonAsync(
            "api/reference/adjustments", request, cancellationToken);

        // 202 -> the pending request; 400 / 409 -> the refusal messages (ALT1, ALT2, open request).
        return await SubmissionResponseReader.ReadAsync(response, cancellationToken);
    }
}