using System.Net.Http.Headers;
using Dashboard.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.News;

public static class NewsRequestBuilder
{
    public static MultipartFormDataContent Build(
        NewsFormData form,
        IReadOnlyList<(IBrowserFile File, Stream Stream)> files,
        IReadOnlyList<string>? keptFiles = null)
    {
        MultipartFormDataContent multipart = new();

        foreach (string storedFileName in keptFiles ?? [])
        {
            multipart.Add(new StringContent(storedFileName), "KeptFiles");
        }

        foreach ((IBrowserFile file, Stream stream) in files)
        {
            StreamContent fileContent = new(stream);

            fileContent.Headers.ContentType =
                MediaTypeHeaderValue.TryParse(
                    file.ContentType,
                    out var parsedContentType)
                    ? parsedContentType
                    : new MediaTypeHeaderValue(
                        "application/octet-stream");

            multipart.Add(
                fileContent,
                "Files",
                Path.GetFileName(file.Name));
        }

        multipart.Add(new StringContent(form.TitleEn.Trim()), "TitleEn");
        multipart.Add(new StringContent(form.TitleEs.Trim()), "TitleEs");
        multipart.Add(new StringContent(form.TitleFr.Trim()), "TitleFr");

        multipart.Add(new StringContent(form.TextEn.Trim()), "TextEn");
        multipart.Add(new StringContent(form.TextEs.Trim()), "TextEs");
        multipart.Add(new StringContent(form.TextFr.Trim()), "TextFr");

        return multipart;
    }
}
