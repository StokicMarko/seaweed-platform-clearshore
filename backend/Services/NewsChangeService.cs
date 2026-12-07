using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;

namespace Services;

public class NewsChangeService(
    INewsRepository newsRepository,
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator,
    IOpenRequestGuard openRequestGuard,
    IChangeRequestSubmitter submitter,
    IOptions<MediaUploadOptions> options) : INewsChangeService
{
    public async Task EnsureCanChangeAsync(int newsId) => await LoadChangeableAsync(newsId);

    public async Task<ChangeRequest> SubmitUpdateAsync(
        int newsId, UpdateNewsCommand command, CancellationToken cancellationToken)
    {
        // Blocked items are refused before anything is validated or stored.
        NewsItem current = await LoadChangeableAsync(newsId);

        List<string> keptNames = command.KeptFiles.Distinct().ToList();
        HashSet<string> currentNames = current.Files.Select(file => file.StoredFileName).ToHashSet();

        ValidationCollector validation = new();
        LocalizedTextValidator.Required("Title", command.Title, validation);
        LocalizedTextValidator.Required("Text", command.Text, validation);

        // Staff can only keep files that really belong to this news item.
        foreach (string name in keptNames.Where(name => !currentNames.Contains(name)))
        {
            validation.Add($"The file '{name}' does not belong to this news item.");
        }

        NewsUploads.CheckFiles(
            command.NewFiles, keptNames.Count, options.Value.MaxFilesPerNews, fileValidator, validation);
        validation.ThrowIfAny();

        List<MediaFile> newFiles = await fileRepository.SaveAllAsync(command.NewFiles, cancellationToken);

        // The update REPLACES the file list, so it must carry the kept files too, or .NET deletes them on approve.
        List<MediaFile> keptFiles = current.Files.Where(file => keptNames.Contains(file.StoredFileName)).ToList();

        NewsSubmission submission = new()
        {
            Title = command.Title!, // checked above
            Text = command.Text!,
            Files = [.. keptFiles, .. newFiles]
        };

        // Only the NEW files go to the submitter: if saving the request fails it deletes them.
        // The kept files are published and must never be deleted here.
        return await submitter.SubmitAsync(
            ChangeTarget.News, ChangeType.Update, newsId, submission,
            newFiles.Select(file => file.StoredFileName).ToList());
    }

    public async Task<ChangeRequest> SubmitDeleteAsync(int newsId)
    {
        await LoadChangeableAsync(newsId);
        return await submitter.SubmitAsync<NewsSubmission>(ChangeTarget.News, ChangeType.Delete, newsId, null, []);
    }

    public Task<List<ChangeRequest>> GetOpenRequestsAsync() =>
        openRequestGuard.GetOpenAsync(ChangeTarget.News);

    private async Task<NewsItem> LoadChangeableAsync(int newsId)
    {
        NewsItem current = await newsRepository.GetSingleAsync(newsId); // 404 when missing
        await openRequestGuard.EnsureNoOpenRequestAsync(ChangeTarget.News, newsId); // 409 when open
        return current;
    }
}