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

    private static void Run(FakeMaxBodySizeFeature feature)
    {
        DefaultHttpContext http = new();
        http.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
        ResourceExecutingContext context = new(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), [], []);

        new NewsRequestSizeLimitFilter(UploadOptions).OnResourceExecuting(context);
    }

    private class FakeMaxBodySizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly { get; set; }
        public long? MaxRequestBodySize { get; set; }
    }
}