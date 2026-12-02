using Entities;
using RepositoryContracts;

namespace Services;

/// Applies approved NEWS change requests. The ONLY class that knows the news payload.
/// SOLID: S = news only. O = found by the registry through TargetType, the review service is not changed.
/// D = gets its repositories through the constructor (DI), so tests can use fakes.
public class NewsChangeRequestApplier(
    INewsRepository newsRepository,
    IFileRepository fileRepository) : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.News;

    public async Task ApplyAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // Only adding news exists for now (UC01).
        if (request.Type != ChangeType.Create)
        {
            throw new ValidationFailedException(["Only adding news is supported."]);
        }

        NewsSubmission submission = ChangeRequestPayload.Read<NewsSubmission>(request);

        ValidationCollector validation = new();
        LocalizedTextValidator.Required("Title", submission.Title, validation);
        LocalizedTextValidator.Required("Text", submission.Text, validation);
        if (FilesOf(submission).Any(IsIncomplete))
        {
            validation.Add("Every file needs a stored file name, an original file name and a content type.");
        }

        validation.ThrowIfAny();

        // Safe to repeat: the data server returns the existing item for the same request id.
        await newsRepository.CreateAsync(submission, request.Id);
    }

    // Decline: remove the files that were uploaded for this request.
    public async Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // A broken payload must not stop the admin from declining. A delete request has no payload.
        NewsSubmission? submission = ChangeRequestPayload.TryRead<NewsSubmission>(request);
        if (submission is null)
        {
            return;
        }

        List<MediaFile> files = FilesOf(submission);
        if (files.Count == 0)
        {
            return;
        }

        // Rule: never delete a file that a published news item uses.
        // If the published news cannot be read, this throws and the request is kept, so nothing is deleted by mistake.
        List<NewsItem> published = await newsRepository.GetManyAsync();
        HashSet<string> inUse = published.SelectMany(news => news.Files).Select(file => file.StoredFileName).ToHashSet();

        foreach (MediaFile file in files.Where(file => !inUse.Contains(file.StoredFileName)))
        {
            await fileRepository.TryDeleteAsync(file.StoredFileName);
        }
    }

    // True when a published news item already uses a file of this request. Then it must not be declined.
    public async Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        NewsSubmission? submission = ChangeRequestPayload.TryRead<NewsSubmission>(request);
        if (submission is null)
        {
            return false;
        }

        // Without files there is nothing a decline could delete, so it cannot hurt published data.
        List<MediaFile> files = FilesOf(submission);
        if (files.Count == 0)
        {
            return false;
        }

        List<NewsItem> published = await newsRepository.GetManyAsync();
        HashSet<string> names = files.Select(file => file.StoredFileName).ToHashSet();
        return published.Any(news => news.Files.Any(file => names.Contains(file.StoredFileName)));
    }

    // Admin preview: every file uploaded for this request (an empty list when there is none).
    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request)
    {
        NewsSubmission? submission = ChangeRequestPayload.TryRead<NewsSubmission>(request);
        if (submission is null)
        {
            return [];
        }

        return FilesOf(submission)
            .Where(file => !IsIncomplete(file))
            .Select(file => new RequestFile(file.StoredFileName, file.OriginalFileName, file.ContentType))
            .ToList();
    }

    // A payload with "files": null must not crash the preview or the decline.
    private static List<MediaFile> FilesOf(NewsSubmission submission) => submission.Files ?? [];

    private static bool IsIncomplete(MediaFile file) =>
        string.IsNullOrWhiteSpace(file.StoredFileName) ||
        string.IsNullOrWhiteSpace(file.OriginalFileName) ||
        string.IsNullOrWhiteSpace(file.ContentType);
}