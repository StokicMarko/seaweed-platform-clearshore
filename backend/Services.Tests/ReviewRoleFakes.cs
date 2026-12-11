using Entities;
using RepositoryContracts;

namespace Services.Tests;

public class FakeUser(int id, UserRole role) : ICurrentUser
{
    public int Id => id;
    public UserRole Role => role;
}

public class ReviewRecordingRepository(ChangeRequest request) : IChangeRequestRepository
{
    public bool Deleted { get; private set; }
    public List<ChangeStatus> StatusUpdates { get; } = [];

    public Task<ChangeRequest> GetSingleAsync(int id) => Task.FromResult(request);

    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) =>
        Task.FromResult(new List<ChangeRequest> { request });

    public Task DeleteAsync(int id)
    {
        Deleted = true;
        return Task.CompletedTask;
    }

    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status)
    {
        StatusUpdates.Add(status);
        request.Status = status;
        return Task.FromResult(request);
    }

    public Task<ChangeRequest> CreateAsync(ChangeRequest newRequest) => throw new NotImplementedException();
}

public class RecordingApplier : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.Media;
    public bool Applied { get; private set; }
    public bool CleanedUp { get; private set; }

    public Task ApplyAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        Applied = true;
        return Task.CompletedTask;
    }

    public Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        CleanedUp = true;
        return Task.CompletedTask;
    }

    public Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request) => [];
}
