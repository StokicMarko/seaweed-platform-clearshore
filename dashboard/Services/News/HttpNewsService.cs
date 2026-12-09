using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.News;

public class HttpNewsService(HttpClient http) : INewsWriter
{
    public Task<MediaSubmissionResult> AddNewsAsync(
        NewsFormData form,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        return NewsUploadSender.SendAsync(
            http,
            HttpMethod.Post,
            "api/news",
            form,
            [],
            files,
            maximumFileBytes,
            cancellationToken);
    }

    public Task<MediaSubmissionResult> UpdateNewsAsync(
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
            $"api/news/{id}",
            form,
            keptFiles,
            files,
            maximumFileBytes,
            cancellationToken);
    }

    public async Task<MediaSubmissionResult> RequestDeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.DeleteAsync(
            $"api/news/{id}",
            cancellationToken);

        return await SubmissionResponseReader.ReadAsync(
            response,
            cancellationToken);
    }
}
