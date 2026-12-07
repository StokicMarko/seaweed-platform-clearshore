using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;

namespace Services;

/// The Add News use case (UC01). Checks rules, stores the files on the data server, creates a pending change request.
/// The news item itself is only created when the Main Admin approves the request.
public class NewsSubmissionService(
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator,
    IChangeRequestSubmitter submitter,
    IOptions<MediaUploadOptions> options) : INewsSubmissionService
{
    public async Task<ChangeRequest> SubmitAsync(AddNewsCommand command, CancellationToken cancellationToken)
    {
        // If any rule is broken, nothing is saved.
        ValidationCollector validation = new();
        LocalizedTextValidator.Required("Title", command.Title, validation);
        LocalizedTextValidator.Required("Text", command.Text, validation);
        NewsUploads.CheckFiles(command.Files, 0, options.Value.MaxFilesPerNews, fileValidator, validation);
        validation.ThrowIfAny();

        // Saves the files one by one. If one save fails, the files already saved are deleted.
        List<MediaFile> files = await fileRepository.SaveAllAsync(command.Files, cancellationToken);

        NewsSubmission submission = new()
        {
            Title = command.Title!, // checked by the validator above
            Text = command.Text!,
            Files = files
        };

        // The submitter deletes the stored files if the request cannot be saved.
        return await submitter.SubmitAsync(
            ChangeTarget.News, ChangeType.Create, null, submission,
            files.Select(file => file.StoredFileName).ToList());
    }
}