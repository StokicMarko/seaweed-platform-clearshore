using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Services;

namespace WebApi.Filters;

/// Raises the request size limit for ONE endpoint (adding news, which can carry several files),
/// so the limit for the rest of the server can stay small.
/// A resource filter runs before model binding, which is when the request body is read.
public class NewsRequestSizeLimitFilter(IOptions<MediaUploadOptions> options) : IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        IHttpMaxRequestBodySizeFeature? feature =
            context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

        // Read-only means the body is already being read, so the limit can no longer change.
        if (feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = options.Value.LargestRequestBytes;
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}