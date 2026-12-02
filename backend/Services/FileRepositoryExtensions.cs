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
}