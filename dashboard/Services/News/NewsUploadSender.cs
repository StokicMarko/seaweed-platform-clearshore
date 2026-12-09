using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.News;

public static class NewsUploadSender
{
    public static async Task<MediaSubmissionResult> SendAsync(
        HttpClient http,
        HttpMethod method,
        string url,
        NewsFormData form,
        IReadOnlyList<string> keptFiles,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken)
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
                NewsRequestBuilder.Build(form, openFiles, keptFiles);

            using HttpRequestMessage request = new(method, url)
            {
                Content = multipart
            };

            using HttpResponseMessage response = await http.SendAsync(
                request,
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
}
