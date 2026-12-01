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

    public Task<ChangeRequest> UpdateAsync(int id, string payloadJson, ChangeStatus status) =>
        throw new NotImplementedException();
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
}