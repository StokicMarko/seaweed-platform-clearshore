using System.Net.Http.Json;
using ApiContracts.News;
using Dashboard.Services;

namespace Dashboard.Services.News;

public sealed class HttpNewsReader(HttpClient http) : INewsReader
{
    public async Task<List<NewsDto>> GetManyAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            "api/news",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The news list could not be loaded. Please try again.",
            cancellationToken);

        List<NewsDto>? news = await response.Content
            .ReadFromJsonAsync<List<NewsDto>>(
                cancellationToken: cancellationToken);

        return news ?? throw new InvalidOperationException(
            "The server returned an empty news list.");
    }

    public async Task<NewsDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"api/news/{id}",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The published news could not be loaded. Please try again.",
            cancellationToken);

        NewsDto? news = await response.Content
            .ReadFromJsonAsync<NewsDto>(
                cancellationToken: cancellationToken);

        return news ?? throw new InvalidOperationException(
            "The server returned an empty published news response.");
    }

    public string GetFileUrl(NewsFileDto file)
    {
        return new Uri(
            http.BaseAddress!,
            file.FileUrl).ToString();
    }
}