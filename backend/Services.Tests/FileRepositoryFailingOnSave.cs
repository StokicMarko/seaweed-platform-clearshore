using RepositoryContracts;

namespace Services.Tests;

// Saves files until call number failOnCall (1 = the first one), then fails like a file server that went down.
public class FileRepositoryFailingOnSave(int failOnCall) : IFileRepository
{
    private int _calls;

    public List<string> Saved { get; } = [];
    public List<string> Deleted { get; } = [];

    public Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken)
    {
        _calls++;
        if (_calls == failOnCall)
        {
            throw new DataAccessException("The file server is down.", new Exception());
        }

        string stored = $"stored-{Saved.Count}{Path.GetExtension(originalFileName)}";
        Saved.Add(stored);
        return Task.FromResult(stored);
    }

    public Task DeleteAsync(string storedFileName)
    {
        Deleted.Add(storedFileName);
        return Task.CompletedTask;
    }

    public Task CopyToAsync(string storedFileName, Stream destination, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}