using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = a simple stand-in, so tests need no Java or database.
public class OneRequestRepository(ChangeRequest request) : IChangeRequestRepository  //returns request, request deleted? 
{
    public bool Deleted { get; private set; }

    public Task<ChangeRequest> GetSingleAsync(int id) => Task.FromResult(request);

    public Task DeleteAsync(int id)
    {
        Deleted = true;
        return Task.CompletedTask;
    }

    public Task<ChangeRequest> CreateAsync(ChangeRequest newRequest) => throw new NotImplementedException();
    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) => throw new NotImplementedException();
    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) => throw new NotImplementedException();
}

// The published media.Acts as media list 
public class PublishedMediaRepository(params Media[] items) : IMediaRepository
{
    public Task<List<Media>> GetManyAsync(string? technologyType) => Task.FromResult(items.ToList());

    public Task<Media> GetSingleAsync(int id) =>
        Task.FromResult(items.FirstOrDefault(item => item.Id == id)
                        ?? throw new NotFoundException("Media not found."));

    public Task CopyFileToAsync(int id, Stream destination, CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<Media> CreateAsync(MediaSubmission submission) => throw new NotImplementedException();
    public Task<Media> UpdateAsync(int id, MediaSubmission submission) => throw new NotImplementedException();
    public Task DeleteAsync(int id) => throw new NotImplementedException();
}

// Writes down which files were deleted (test)
public class RecordingFileRepository : IFileRepository
{
    public List<string> Deleted { get; } = [];

    public Task DeleteAsync(string storedFileName)
    {
        Deleted.Add(storedFileName);
        return Task.CompletedTask;
    }

    public Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task CopyToAsync(string storedFileName, Stream destination, CancellationToken cancellationToken) => throw new NotImplementedException();
}

// Only the Main Admin may decline.
public class AdminUser : ICurrentUser
{
    public int Id => 1;
    public UserRole Role => UserRole.MainAdmin;
}