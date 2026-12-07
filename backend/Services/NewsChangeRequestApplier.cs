using Entities;
using RepositoryContracts;

namespace Services;

/// Applies approved NEWS change requests (create, update, delete). The ONLY class that knows the news payload.
/// SOLID: S = news only. O = found by the registry through TargetType, the review service is not changed.
/// D = gets its repositories through the constructor (DI), so tests can use fakes.
public class NewsChangeRequestApplier(
    INewsRepository newsRepository,
    IFileRepository fileRepository) : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.News;

    public async Task ApplyAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        switch (request.Type)
        {
            case ChangeType.Create:
                await ApplyCreateAsync(request);
                break;
            case ChangeType.Update:
                await ApplyUpdateAsync(request);
                break;
            case ChangeType.Delete:
                await ApplyDeleteAsync(request);
                break;
            default:
                throw new InvalidOperationException($"Unknown change type {request.Type}.");
        }
    }

    // Decline: remove the files that were uploaded for this request.
    public async Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // A delete request has no payload and no new file.
        if (request.Type == ChangeType.Delete)
        {
            return;
        }

        // A broken payload must not stop the admin from declining.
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

        // Rule (#172): never delete a file that a published news item uses.
        // An edit carries its kept files too, and those are published, so only the NEW files are removed here.
        // If the published news cannot be read, this throws and the request is kept, so nothing is deleted by mistake.
        List<NewsItem> published = await newsRepository.GetManyAsync();
        HashSet<string> inUse = published.SelectMany(news => news.Files).Select(file => file.StoredFileName).ToHashSet();

        foreach (MediaFile file in files.Where(file => !inUse.Contains(file.StoredFileName)))
        {
            await fileRepository.TryDeleteAsync(file.StoredFileName);
        }
    }

    // True when the real data already shows this change. Then it must not be declined or returned.
    public async Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // Delete: applied when the item is gone.
        if (request.Type == ChangeType.Delete)
        {
            return request.TargetId is int deletedId && await FindNewsAsync(deletedId) is null;
        }

        // Update: applied when the item changed after the request was made.
        // The files cannot tell: an edit KEEPS published files, so they are in use before approving too.
        if (request.Type == ChangeType.Update)
        {
            if (request.TargetId is not int updatedId)
            {
                return false;
            }

            NewsItem? current = await FindNewsAsync(updatedId);
            return current is not null && current.UpdatedAt > request.CreatedAt;
        }

        // Create: applied when a published item uses a file of this request.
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

    // Admin preview: every file of this request (an edit shows kept + new files). Empty list when there is none.
    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request)
    {
        if (request.Type == ChangeType.Delete)
        {
            return [];
        }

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

    private async Task ApplyCreateAsync(ChangeRequest request)
    {
        NewsSubmission submission = ReadValidSubmission(request);

        // Safe to repeat: the data server returns the existing item for the same request id.
        await newsRepository.CreateAsync(submission, request.Id);
    }

    private async Task ApplyUpdateAsync(ChangeRequest request)
    {
        int id = RequireTargetId(request);
        NewsSubmission submission = ReadValidSubmission(request);

        // Read first: we need the old file list to know which files are unused afterwards. NotFound = 404.
        NewsItem current = await newsRepository.GetSingleAsync(id);

        await newsRepository.UpdateAsync(id, submission);

        // Row first, files second: the worst case is an unused file, never a news item without its file.
        // Only old files that the new list left out are deleted. On a repeat the lists already match.
        HashSet<string> kept = submission.Files.Select(file => file.StoredFileName).ToHashSet();
        List<string> removed = current.Files
            .Select(file => file.StoredFileName)
            .Where(name => !kept.Contains(name))
            .ToList();
        await fileRepository.TryDeleteAllAsync(removed);
    }

    private async Task ApplyDeleteAsync(ChangeRequest request)
    {
        int id = RequireTargetId(request);

        NewsItem current;
        try
        {
            current = await newsRepository.GetSingleAsync(id);
            await newsRepository.DeleteAsync(id);
        }
        catch (NotFoundException)
        {
            // Already deleted by an earlier approval: the goal is reached, so repeating is safe.
            return;
        }

        await fileRepository.TryDeleteAllAsync(current.Files.Select(file => file.StoredFileName).ToList());
    }

    // Shared by create and update: the same rules as when the news was submitted.
    private static NewsSubmission ReadValidSubmission(ChangeRequest request)
    {
        NewsSubmission submission = ChangeRequestPayload.Read<NewsSubmission>(request);

        ValidationCollector validation = new();
        LocalizedTextValidator.Required("Title", submission.Title, validation);
        LocalizedTextValidator.Required("Text", submission.Text, validation);

        // "files": null would mean "remove every file" on an update, so it is refused. An empty list is fine.
        if (submission.Files is null)
        {
            validation.Add("The files list is missing.");
        }
        else if (submission.Files.Any(IsIncomplete))
        {
            validation.Add("Every file needs a stored file name, an original file name and a content type.");
        }

        validation.ThrowIfAny();
        return submission;
    }

    // Null when the item does not exist.
    private async Task<NewsItem?> FindNewsAsync(int id)
    {
        try
        {
            return await newsRepository.GetSingleAsync(id);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    private static int RequireTargetId(ChangeRequest request) =>
        request.TargetId ?? throw new ValidationFailedException(["The change request has no target id."]);

    // A payload with "files": null must not crash the preview or the decline.
    private static List<MediaFile> FilesOf(NewsSubmission submission) => submission.Files ?? [];

    private static bool IsIncomplete(MediaFile file) =>
        string.IsNullOrWhiteSpace(file.StoredFileName) ||
        string.IsNullOrWhiteSpace(file.OriginalFileName) ||
        string.IsNullOrWhiteSpace(file.ContentType);
}