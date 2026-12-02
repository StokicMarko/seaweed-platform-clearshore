using RepositoryContracts;

namespace Services;

public static class FileRepositoryExtensions
{
    // Deletes a file as cleanup.
    public static async Task TryDeleteAsync(this IFileRepository fileRepository, string storedFileName)
    {
        try
        {
            await fileRepository.DeleteAsync(storedFileName);
        }
        catch (Exception e) when (e is DataAccessException or NotFoundException)
        {
        }
    }

    // Deletes several files as cleanup. One failed delete does not stop the next one.
    public static async Task TryDeleteAllAsync(
        this IFileRepository fileRepository, IEnumerable<string> storedFileNames)
    {
        foreach (string storedFileName in storedFileNames)
        {
            await fileRepository.TryDeleteAsync(storedFileName);
        }
    }
}