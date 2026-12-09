using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.News;

public class HttpNewsService(HttpClient http) : INewsWriter
{
    public async Task<MediaSubmissionResult> AddNewsAsync(
        NewsFormData form,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        List<(IBrowserFile File, Stream Stream)> openFiles = new();

        try
        {
            foreach (IBrowserFile file in files)
            {
                openFiles.Add((
                    file,
                    file.OpenReadStream(maximumFileBytes, cancellationToken)));
            }

            using MultipartFormDataContent multipart =
                NewsRequestBuilder.Build(form, openFiles);

            using HttpResponseMessage response = await http.PostAsync(
                "api/news",
                multipart,
                cancellationToken);

            return await SubmissionResponseReader.ReadAsync(
                response,
                cancellationToken);
        }
        finally
        {
            foreach ((IBrowserFile _, Stream stream) in openFiles)
            {
                await stream.DisposeAsync();
            }
        }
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
