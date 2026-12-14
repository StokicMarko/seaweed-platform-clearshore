using Entities;
using RepositoryContracts;

namespace Services.Tests;

//  acts like a data server that is down when we try to save a change request.
// test what ChangeRequestSubmitter does on failure
//Dependency injection makes it work: submitter depends on the IChangeRequestRepository interface, not on the gRPC class (dependency inversion), and receives it in its constructor.
public class FailingChangeRequestRepository : IChangeRequestRepository //done by Alex but moved because of organization
{
    // Check:  exact error object reaches the caller, even if deleting the stored files fails too.
    public DataAccessException Error { get; } = new("The data server is down.", new Exception());

    // Saving is the call that fails.
    public Task<ChangeRequest> CreateAsync(ChangeRequest request) => throw Error;

    // The submitter does not use these. If a test calls one by mistake, it throws.
    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) => throw new NotImplementedException();
    public Task<ChangeRequest> GetSingleAsync(int id) => throw new NotImplementedException();
    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) => throw new NotImplementedException();
    public Task DeleteAsync(int id) => throw new NotImplementedException();
}

/// Another request for the same item wins the race: saving hits the unique index, and the winner is now stored.
public class RacingChangeRequestRepository(ChangeRequest winner) : IChangeRequestRepository
{
    public Task<ChangeRequest> CreateAsync(ChangeRequest request) =>
        throw new AlreadyExistsException("This item already has an open change request");

    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) =>
        Task.FromResult(new List<ChangeRequest> { winner });

    public Task<ChangeRequest> GetSingleAsync(int id) => throw new NotImplementedException();
    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) => throw new NotImplementedException();
    public Task DeleteAsync(int id) => throw new NotImplementedException();
}