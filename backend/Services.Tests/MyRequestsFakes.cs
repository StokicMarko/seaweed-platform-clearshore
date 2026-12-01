using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fakes replace the gRPC repository, so tests run without Java or a database.
// --> service depends on interfaces.

// Remembers which user id the service asked for.
public class FakeMyRequestsRepository : IMyRequestsRepository
{
    public int? AskedFor { get; private set; }

    public Task<List<ChangeRequest>> GetByRequesterAsync(int requestedBy)
    {
        AskedFor = requestedBy;
        return Task.FromResult(new List<ChangeRequest>());
    }

    // What the service tried to save.
    public string? SavedPayload { get; private set; }
    public ChangeStatus? SavedStatus { get; private set; }

    // Set to true to act as if the data server failed.
    public bool FailOnUpdate { get; set; }

    public Task<ChangeRequest> UpdateAsync(int id, string payloadJson, ChangeStatus status)
    {
        if (FailOnUpdate)
        {
            throw new DataAccessException("The data server failed.", new Exception());
        }

        SavedPayload = payloadJson;
        SavedStatus = status;
        return Task.FromResult(new ChangeRequest { Id = id, Status = status, PayloadJson = payloadJson });
    }
}


public class SingleRequestRepository(ChangeRequest stored) : IChangeRequestRepository
{
    public Task<ChangeRequest> GetSingleAsync(int id) =>
        id == stored.Id
            ? Task.FromResult(stored)
            : throw new NotFoundException("Change request not found.");

    public Task<ChangeRequest> CreateAsync(ChangeRequest request) => throw new NotImplementedException();
    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) =>
        throw new NotImplementedException();
    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) => throw new NotImplementedException();
    public Task DeleteAsync(int id) => throw new NotImplementedException();
    
    
    
    // Remembers which files were saved and deleted.
    public class DeleteTrackingFileRepository : IFileRepository
    {
        public List<string> Saved { get; } = [];
        public List<string> Deleted { get; } = [];

        public Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken)
        {
            Saved.Add("new-stored.png");
            return Task.FromResult("new-stored.png");
        }

        public Task DeleteAsync(string storedFileName)
        {
            Deleted.Add(storedFileName);
            return Task.CompletedTask;
        }

        public Task CopyToAsync(string storedFileName, Stream destination, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }
}