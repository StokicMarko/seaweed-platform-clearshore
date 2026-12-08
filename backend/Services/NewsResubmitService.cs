using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;

namespace Services;
//atrying to remember tiers: the dashboard sends REST to .NET. This service holds the rules and calls repository interfaces. Their gRPC implementations call the Java server, which uses PostgreSQL.


/// Business rules for resubmitting a returned news request
/// No open request check: updates the open request - does not create a new one
public class NewsResubmitService(
    IReturnedRequestGuard returnedRequestGuard,
    IMyRequestsRepository myRequestsRepository,
    INewsRepository newsRepository,
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator,
    IOptions<MediaUploadOptions> options) : INewsResubmitService
{
    public async Task<ChangeRequest> ResubmitAsync(
        int id, UpdateNewsCommand command, CancellationToken cancellationToken)
    {
        // My request, returned, not a delete, and a news request.
        ChangeRequest request = await returnedRequestGuard.GetEditableAsync(id, ChangeTarget.News);

        NewsSubmission previous = ChangeRequestPayload.Read<NewsSubmission>(request);
        List<MediaFile> previousFiles = previous.Files ?? [];

        List<string> keptNames = command.KeptFiles.Distinct().ToList();
        HashSet<string> previousNames = previousFiles.Select(file => file.StoredFileName).ToHashSet();

        ValidationCollector validation = new();
        LocalizedTextValidator.Required("Title", command.Title, validation);
        LocalizedTextValidator.Required("Text", command.Text, validation);

        // Only files of this request can be kept.
        foreach (string name in keptNames.Where(name => !previousNames.Contains(name)))
        {
            validation.Add($"The file '{name}' does not belong to this request.");
        }

        NewsUploads.CheckFiles(
            command.NewFiles, keptNames.Count, options.Value.MaxFilesPerNews, fileValidator, validation);
        validation.ThrowIfAny();

        // Read before anything is stored: if this fails, nothing has changed.
        List<string> unused = await FindUnusedAsync(previousNames.Except(keptNames).ToList());

        List<MediaFile> newFiles = await fileRepository.SaveAllAsync(command.NewFiles, cancellationToken);
        List<MediaFile> keptFiles = previousFiles.Where(file => keptNames.Contains(file.StoredFileName)).ToList();

        NewsSubmission updated = new()
        {
            Title = command.Title!, // checked above
            Text = command.Text!,
            Files = [.. keptFiles, .. newFiles]
        };

        ChangeRequest saved;
        try
        {
            saved = await myRequestsRepository.UpdateAsync(
                id, JsonSerializer.Serialize(updated, ChangeRequestJson.Options), ChangeStatus.Pending);
        }
        catch
        {
            await fileRepository.TryDeleteAllAsync(newFiles.Select(file => file.StoredFileName).ToList());
            throw;
        }

        // Dropped files go only after the request is saved :P
        await fileRepository.TryDeleteAllAsync(unused);
        return saved;
    }

    //// Dropped files that no published news uses.  published file stays.
    private async Task<List<string>> FindUnusedAsync(List<string> dropped)
    {
        if (dropped.Count == 0)
        {
            return [];
        }

        List<NewsItem> published = await newsRepository.GetManyAsync();
        HashSet<string> inUse = published.SelectMany(news => news.Files).Select(file => file.StoredFileName).ToHashSet();
        return dropped.Where(name => !inUse.Contains(name)).ToList();
    }
}