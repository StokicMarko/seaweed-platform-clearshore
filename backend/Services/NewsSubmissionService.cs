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
        CheckFiles(command.Files, validation);
        validation.ThrowIfAny();

        // Save the files one by one; the data server chooses a unique stored name for each.
        List<string> storedFileNames = [];
        List<MediaFile> files = [];
        try
        {
            foreach (NewsUploadFile file in command.Files)
            {
                string storedFileName = await fileRepository.SaveAsync(file.Content, file.FileName, cancellationToken);
                storedFileNames.Add(storedFileName);
                files.Add(new MediaFile(
                    StoredFileName: storedFileName,
                    OriginalFileName: file.FileName,
                    ContentType: MediaSubmissionRules.ContentTypeOrDefault(file.ContentType)));
            }
        }
        catch
        {
            // One save failed: remove the files that were already saved, keep the original error.
            await fileRepository.TryDeleteAllAsync(storedFileNames);
            throw;
        }

        NewsSubmission submission = new()
        {
            Title = command.Title!, // checked by the validator above
            Text = command.Text!,
            Files = files
        };

        // The submitter deletes the stored files if the request cannot be saved.
        return await submitter.SubmitAsync(ChangeTarget.News, ChangeType.Create, null, submission, storedFileNames);
    }

    private void CheckFiles(List<NewsUploadFile> files, ValidationCollector validation)
    {
        int maxFiles = options.Value.MaxFilesPerNews;
        if (files.Count > maxFiles)
        {
            validation.Add($"A news item can have at most {maxFiles} files.");
        }

        // Same rules as media: allowed extensions and size.
        foreach (NewsUploadFile file in files)
        {
            fileValidator.Check(file.FileName, file.Length, validation);
        }
    }
}