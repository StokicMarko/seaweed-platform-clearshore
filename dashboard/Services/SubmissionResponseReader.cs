using System.Net;
using System.Net.Http.Json;
using ApiContracts.ChangeRequests;
using Dashboard.Services.Media;

namespace Dashboard.Services;

public static class SubmissionResponseReader
{
    public static async Task<MediaSubmissionResult> ReadAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        if (response.StatusCode == HttpStatusCode.Accepted)
        {
            ChangeRequestDto? request = await response.Content
                .ReadFromJsonAsync<ChangeRequestDto>(
                    cancellationToken: cancellationToken);

            if (request is not null &&
                request.Id > 0 &&
                string.Equals(
                    request.Status,
                    "Pending",
                    StringComparison.OrdinalIgnoreCase))
            {
                return new MediaSubmissionResult
                {
                    Request = request
                };
            }

            return new MediaSubmissionResult
            {
                Errors = new()
                {
                    "We could not confirm that your submission was saved. Please try again in a moment."
                }
            };
        }

        return new MediaSubmissionResult
        {
            Errors = await ApiErrorReader.ReadAsync(
                response,
                cancellationToken)
        };
    }
}
