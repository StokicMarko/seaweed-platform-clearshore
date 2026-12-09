using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.MyRequests;

public interface IMyNewsRequestWriter
{
    Task<MediaSubmissionResult> ResubmitNewsAsync(
        int id,
        NewsFormData form,
        IReadOnlyList<string> keptFiles,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default);
}
