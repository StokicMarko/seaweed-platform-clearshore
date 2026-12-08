using System.Text;
using Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using WebApi.Filters;
using Xunit;

namespace Services.Tests;

public class NewsRequestSizeLimitFilterTests
{
    private const long OneMb = 1024 * 1024;

    private static readonly IOptions<MediaUploadOptions> UploadOptions = Options.Create(new MediaUploadOptions
    {
        MaxFilesPerNews = 5,
        Rules = new Dictionary<MediaType, MediaFileRule>
        {
            [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 200 * OneMb }
        }
    });

    [Fact]
    public void Raises_the_limit_of_this_request_to_the_news_limit()
    {
        FakeMaxBodySizeFeature feature = new() { MaxRequestBodySize = 201 * OneMb };

        Run(feature);

        Assert.Equal(5 * 200 * OneMb + OneMb, feature.MaxRequestBodySize);
    }

    [Fact]
    public void Leaves_the_limit_alone_when_it_can_no_longer_change()
    {
        FakeMaxBodySizeFeature feature = new() { MaxRequestBodySize = 201 * OneMb, IsReadOnly = true };

        Run(feature);

        Assert.Equal(201 * OneMb, feature.MaxRequestBodySize);
    }

    // #233: the form limit of the server (set from the biggest ONE file) is per file, not per request.
    // Two big videos, together bigger than that limit, must still be accepted.
    // Small sizes keep the test fast: the form limit is 3 MB, the two files are 2 MB each.
    [Fact]
    public async Task Accepts_several_large_files_that_are_together_bigger_than_the_form_limit()
    {
        FormOptions serverWide = new() { MultipartBodyLengthLimit = 3 * OneMb };
        DefaultHttpContext http = MultipartRequest(fileCount: 2, bytesPerFile: (int)(2 * OneMb));
        http.Features.Set<IFormFeature>(new FormFeature(http.Request, serverWide));

        Run(http, new FakeMaxBodySizeFeature { MaxRequestBodySize = 3 * OneMb });

        IFormCollection form = await http.Request.ReadFormAsync();
        Assert.Equal(2, form.Files.Count);
    }

    private static void Run(FakeMaxBodySizeFeature feature) => Run(new DefaultHttpContext(), feature);

    private static void Run(DefaultHttpContext http, FakeMaxBodySizeFeature feature)
    {
        http.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
        ResourceExecutingContext context = new(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), [], []);

        new NewsRequestSizeLimitFilter(UploadOptions).OnResourceExecuting(context);
    }

    private static DefaultHttpContext MultipartRequest(int fileCount, int bytesPerFile)
    {
        const string boundary = "test-boundary";
        MemoryStream body = new();

        for (int i = 0; i < fileCount; i++)
        {
            byte[] head = Encoding.UTF8.GetBytes(
                $"--{boundary}\r\nContent-Disposition: form-data; name=\"Files\"; filename=\"v{i}.mp4\"\r\n" +
                "Content-Type: video/mp4\r\n\r\n");
            body.Write(head);
            body.Write(new byte[bytesPerFile]);
            body.Write("\r\n"u8);
        }
        body.Write(Encoding.UTF8.GetBytes($"--{boundary}--\r\n"));
        body.Position = 0;

        DefaultHttpContext http = new();
        http.Request.ContentType = $"multipart/form-data; boundary={boundary}";
        http.Request.ContentLength = body.Length;
        http.Request.Body = body;
        return http;
    }

    private class FakeMaxBodySizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly { get; set; }
        public long? MaxRequestBodySize { get; set; }
    }
}