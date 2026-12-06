namespace Dashboard.Services;

public static class HttpResponseChecks
{
    public static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string fallbackMessage,
        CancellationToken cancellationToken = default)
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
            string.IsNullOrWhiteSpace(message)
                ? fallbackMessage
                : message,
            null,
            response.StatusCode);
    }
}