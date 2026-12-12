using Entities;
using Xunit;

namespace Services.Tests;

public class ReviewRoleTests
{
    private static readonly ICurrentUser Staff = new FakeUser(2, UserRole.Staff);
    private static readonly ICurrentUser MainAdmin = new FakeUser(1, UserRole.MainAdmin);

    private readonly ReviewRecordingRepository _requests = new(PendingUpdate());
    private readonly RecordingApplier _applier = new();

    [Fact]
    public async Task Staff_is_refused_on_approve()
    {
        await Assert.ThrowsAsync<NotAllowedException>(() => Service(Staff).ApproveAsync(1));

        Assert.False(_applier.Applied);
        Assert.False(_requests.Deleted);
    }

    [Fact]
    public async Task Staff_is_refused_on_decline()
    {
        await Assert.ThrowsAsync<NotAllowedException>(() => Service(Staff).DeclineAsync(1));

        Assert.False(_applier.CleanedUp);
        Assert.False(_requests.Deleted);
    }

    [Fact]
    public async Task Staff_is_refused_on_return()
    {
        await Assert.ThrowsAsync<NotAllowedException>(() => Service(Staff).ReturnAsync(1));

        Assert.Empty(_requests.StatusUpdates);
    }

    [Fact]
    public async Task Staff_is_refused_on_the_pending_list()
    {
        await Assert.ThrowsAsync<NotAllowedException>(() => Service(Staff).GetPendingAsync());
    }

    [Fact]
    public async Task Main_admin_may_approve()
    {
        await Service(MainAdmin).ApproveAsync(1);

        Assert.True(_applier.Applied);
        Assert.True(_requests.Deleted);
    }

    [Fact]
    public async Task Main_admin_may_decline()
    {
        await Service(MainAdmin).DeclineAsync(1);

        Assert.True(_applier.CleanedUp);
        Assert.True(_requests.Deleted);
    }

    [Fact]
    public async Task Main_admin_may_return()
    {
        ChangeRequest returned = await Service(MainAdmin).ReturnAsync(1);

        Assert.Equal(ChangeStatus.Returned, returned.Status);
        Assert.Equal([ChangeStatus.Returned], _requests.StatusUpdates);
    }

    private ChangeRequestReviewService Service(ICurrentUser user) =>
        new(_requests,
            new ChangeRequestApplierRegistry([_applier]),
            new RecordingFileRepository(),
            user);

    private static ChangeRequest PendingUpdate() => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = ChangeType.Update,
        TargetId = 5,
        PayloadJson = "{}",
        Status = ChangeStatus.Pending,
        CreatedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)
    };
}
