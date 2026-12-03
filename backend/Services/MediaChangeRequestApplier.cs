using Entities;
using RepositoryContracts;

namespace Services;

/// Applies approved MEDIA change requests (create, update, delete). The ONLY class that knows the media payload.
/// SOLID: S = media only. D = gets its repositories through the constructor (DI), so tests can use fakes.
public class MediaChangeRequestApplier(
    IMediaRepository mediaRepository,
    IFileRepository fileRepository) : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.Media;

    // Cancellation token = stop button for the request.
    // Repos take no cancellation token (yet at least), it stays so the interface is the same for every applier.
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

    // Decline: remove the file that was uploaded for this request.
    public async Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // A delete request has no payload and no new file.
        if (request.Type == ChangeType.Delete)
        {
            return;
        }

        // A broken payload must not stop the admin from declining. Nothing is known about a file, decline continues.
        MediaSubmission? submission = ChangeRequestPayload.TryRead<MediaSubmission>(request);

        // Not set = the update kept the current file, which must NOT be deleted.
        if (submission?.StoredFileName is not null)
        {
            await fileRepository.TryDeleteAsync(submission.StoredFileName);
        }
    }

    public async Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken) // data shows the change has happened?
    {
        // Delete: applied when the item is gone.
        if (request.Type == ChangeType.Delete)
        {
            return request.TargetId is int deletedId && await FindMediaAsync(deletedId) is null;
        }

        // A broken payload must not stop the admin from declining.
        MediaSubmission? submission = ChangeRequestPayload.TryRead<MediaSubmission>(request);
        if (submission is null)
        {
            return false;
        }

        // New file: applied when a published item uses it.
        if (submission.StoredFileName is not null)
        {
            List<Media> published = await mediaRepository.GetManyAsync(null); // no technology filter = all
            return published.Any(media => media.StoredFileName == submission.StoredFileName);
        }

        // Update that keeps the file: applied when the item changed after the request was made.
        if (request.Type == ChangeType.Update && request.TargetId is int updatedId)
        {
            Media? current = await FindMediaAsync(updatedId);
            return current is not null && current.UpdatedAt > request.CreatedAt;
        }

        return false;
    }

    // Admin preview: the file uploaded for this request (none for a delete, or an update that keeps the file).
    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request)
    {
        // A delete request carries no new file.
        if (request.Type == ChangeType.Delete)
        {
            return [];
        }

        // A broken payload has no known file. The preview shows nothing instead of failing.
        MediaSubmission? submission = ChangeRequestPayload.TryRead<MediaSubmission>(request);
        if (submission is null)
        {
            return [];
        }

        // Not set = the update kept the current file, so this request carries no new file.
        if (string.IsNullOrWhiteSpace(submission.StoredFileName)
            || string.IsNullOrWhiteSpace(submission.OriginalFileName)
            || string.IsNullOrWhiteSpace(submission.ContentType))
        {
            return [];
        }

        return [new RequestFile(submission.StoredFileName, submission.OriginalFileName, submission.ContentType)];
    }

    private async Task ApplyCreateAsync(ChangeRequest request)
    {
        MediaSubmission submission = ChangeRequestPayload.Read<MediaSubmission>(request);

        // A new media item needs its file: all four file fields must be there.
        ValidationCollector validation = new();
        CheckAllFileFieldsPresent(submission, validation);
        validation.ThrowIfAny();

        // Safe to repeat: the data server returns the existing item for the same stored file name.
        await mediaRepository.CreateAsync(submission);
    }

    private async Task ApplyUpdateAsync(ChangeRequest request)
    {
        int id = RequireTargetId(request);
        MediaSubmission submission = ChangeRequestPayload.Read<MediaSubmission>(request);

        ValidationCollector validation = new();
        CheckFileFieldsAllOrNone(submission, validation);
        validation.ThrowIfAny();

        // Read first: we need the old stored file name to delete it later. NotFound = 404.
        Media current = await mediaRepository.GetSingleAsync(id);

        await mediaRepository.UpdateAsync(id, submission);

        // Only a new file name means the old file is now unused. On a repeat the names already match.
        if (submission.StoredFileName is not null && submission.StoredFileName != current.StoredFileName)
        {
            await fileRepository.TryDeleteAsync(current.StoredFileName);
        }
    }

    private async Task ApplyDeleteAsync(ChangeRequest request)
    {
        int id = RequireTargetId(request);

        Media current;
        try
        {
            current = await mediaRepository.GetSingleAsync(id);
            await mediaRepository.DeleteAsync(id);
        }
        catch (NotFoundException)
        {
            // Already deleted by an earlier approval: the goal is reached, so repeating is safe.
            return;
        }

        // Row first, file second: the worst case is an unused file, never a row without its file.
        await fileRepository.TryDeleteAsync(current.StoredFileName);
    }

    // Null when the item does not exist.
    private async Task<Media?> FindMediaAsync(int id)
    {
        try
        {
            return await mediaRepository.GetSingleAsync(id);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    private static int RequireTargetId(ChangeRequest request) =>
        request.TargetId ?? throw new ValidationFailedException(["The change request has no target id."]);

    private static void CheckAllFileFieldsPresent(MediaSubmission submission, ValidationCollector validation)
    {
        if (submission.MediaType is null)
        {
            validation.Add("The media type is missing.");
        }

        if (IsMissing(submission.OriginalFileName))
        {
            validation.Add("The original file name is missing.");
        }

        if (IsMissing(submission.StoredFileName))
        {
            validation.Add("The stored file name is missing.");
        }

        if (IsMissing(submission.ContentType))
        {
            validation.Add("The content type is missing.");
        }
    }

    // An update either brings a whole new file (all four) or keeps the current one (none).
    private static void CheckFileFieldsAllOrNone(MediaSubmission submission, ValidationCollector validation)
    {
        int filled = new[]
        {
            submission.MediaType is not null,
            !IsMissing(submission.OriginalFileName),
            !IsMissing(submission.StoredFileName),
            !IsMissing(submission.ContentType)
        }.Count(isFilled => isFilled);

        if (filled != 0 && filled != 4)
        {
            validation.Add("The file information must be complete, or left empty to keep the current file.");
        }
    }

    private static bool IsMissing(string? value) => string.IsNullOrWhiteSpace(value);
}