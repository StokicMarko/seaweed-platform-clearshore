using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.News;

public interface INewsWriter
{
    /// Proposes a new news item with zero or more files.
    Task<MediaSubmissionResult> AddNewsAsync(
        NewsFormData form,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default);


    /// Proposes a change to a published news item.
    /// keptFiles are the stored names of the current files that stay.
    Task<MediaSubmissionResult> UpdateNewsAsync(
        int id,
        NewsFormData form,
        IReadOnlyList<string> keptFiles,
        IReadOnlyList<IBrowserFile> files,
        long maximumFileBytes,
        CancellationToken cancellationToken = default);

    Task<MediaSubmissionResult> RequestDeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}