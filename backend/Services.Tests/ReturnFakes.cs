using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Records every status the service writes. OneRequestRepository throws in UpdateStatusAsync, so Return needs this one.
public class StatusRecordingRequestRepository(ChangeRequest request) : IChangeRequestRepository
{
    public List<ChangeStatus> StatusUpdates { get; } = [];

    public Task<ChangeRequest> GetSingleAsync(int id) => Task.FromResult(request);

    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status)
    {
        StatusUpdates.Add(status);
        request.Status = status;
        return Task.FromResult(request);
    }

    public Task DeleteAsync(int id) => throw new NotImplementedException();
    public Task<ChangeRequest> CreateAsync(ChangeRequest newRequest) => throw new NotImplementedException();
    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) => throw new NotImplementedException();
}