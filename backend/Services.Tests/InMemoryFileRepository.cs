using RepositoryContracts;

namespace Services.Tests;

// Fake = a simple stand in, so tests need no Java or database.
// Acts like the file server: knows which stored files exist and writes down every delete.
public class InMemoryFileRepository : IFileRepository
{
    private readonly HashSet<string> _existing = [];

    // Every file the applier asked to delete, in order.
    public List<string> DeleteAttempts { get; } = [];

    // True = the file server is down, every delete fails.
    public bool FailOnDelete { get; set; }

    // Puts a file on the "server" before the test starts.
    public void Seed(string storedFileName) => _existing.Add(storedFileName);

    public bool Exists(string storedFileName) => _existing.Contains(storedFileName);

    public Task DeleteAsync(string storedFileName)
    {
        DeleteAttempts.Add(storedFileName);

        if (FailOnDelete)
        {
            throw new DataAccessException("The file server is down.", new Exception());
        }

        // Like the real server: a file that is not there is a NotFoundException.
        if (!_existing.Remove(storedFileName))
        {
            throw new NotFoundException("File not found.");
        }

        return Task.CompletedTask;
    }

    // Not used by the applier.
    public Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CopyToAsync(string storedFileName, Stream destination, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}