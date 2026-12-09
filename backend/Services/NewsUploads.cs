using Entities;
using RepositoryContracts;

namespace Services;

/// File rules and saving shared by Add News (UC01) and Edit News (UC02).
public static class NewsUploads
{
    /// Max count (kept + new), the same extension and size rules as media, and no 3D models.
    public static void CheckFiles(
        IReadOnlyCollection<NewsUploadFile> newFiles,
        int keptCount,
        int maxFiles,
        IMediaFileValidator fileValidator,
        ValidationCollector validation)
    {
        if (keptCount + newFiles.Count > maxFiles)
        {
            validation.Add($"A news item can have at most {maxFiles} files.");
        }

        foreach (NewsUploadFile file in newFiles)
        {
            MediaType? type = fileValidator.Check(file.FileName, file.Length, validation);

            if (type == MediaType.Model3D)
            {
                validation.Add($"The file '{file.FileName}' is a 3D model. News can only have pictures and videos.");
            }
        }
    }

    /// Saves the files one by one; the data server chooses a unique stored name for each.
    /// If one save fails, the files already saved are deleted and the original error is rethrown.
    public static async Task<List<MediaFile>> SaveAllAsync(
        this IFileRepository fileRepository, IEnumerable<NewsUploadFile> files, CancellationToken cancellationToken)
    {
        List<MediaFile> saved = [];
        try
        {
            foreach (NewsUploadFile file in files)
            {
                string storedFileName = await fileRepository.SaveAsync(file.Content, file.FileName, cancellationToken);
                saved.Add(new MediaFile(
                    StoredFileName: storedFileName,
                    OriginalFileName: file.FileName,
                    ContentType: MediaSubmissionRules.ContentTypeOrDefault(file.ContentType)));
            }
        }
        catch
        {
            await fileRepository.TryDeleteAllAsync(saved.Select(file => file.StoredFileName).ToList());
            throw;
        }

        return saved;
    }
}