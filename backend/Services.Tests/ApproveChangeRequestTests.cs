using System.Text.Json;
using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// Arrange, Act, Assert, same style as DeclineChangeRequestTests and ReturnChangeRequestTests.
// Approve through the REAL review service and the REAL media applier. Only the repositories are fakes.
public class ApproveChangeRequestTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryMediaRepository _media = new();
    private readonly InMemoryFileRepository _files = new();

    // Approve, one test for each kind of request

    [Fact]
    public async Task Approve_a_create_publishes_the_item_and_erases_the_request()
    {
        _files.Seed("new.png");
        OneRequestRepository requests = new(Request(ChangeType.Create, null, Payload("new.png")));

        await Service(requests).ApproveAsync(1);

        Media created = Assert.Single(_media.Items);
        Assert.Equal("new.png", created.StoredFileName);
        Assert.True(_files.Exists("new.png"));
        Assert.True(requests.Deleted);
    }

    [Fact]
    public async Task Approve_an_update_with_a_new_file_swaps_the_file_and_erases_the_request()
    {
        Media item = _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        _files.Seed("new.png");
        OneRequestRepository requests = new(Request(ChangeType.Update, 5, Payload("new.png")));

        await Service(requests).ApproveAsync(1);

        Assert.Equal("new.png", item.StoredFileName);
        Assert.False(_files.Exists("old.png"));   // .NET deletes the replaced file
        Assert.True(_files.Exists("new.png"));
        Assert.True(requests.Deleted);
    }

    [Fact]
    public async Task Approve_an_update_that_keeps_the_file_changes_the_text_and_deletes_no_file()
    {
        Media item = _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        OneRequestRepository requests = new(Request(ChangeType.Update, 5, Payload(null)));

        await Service(requests).ApproveAsync(1);

        Assert.Equal("old.png", item.StoredFileName);
        Assert.Equal(new LocalizedText("en", "es", "fr"), item.Title);
        Assert.Empty(_files.DeleteAttempts);
        Assert.True(requests.Deleted);
    }

    [Fact]
    public async Task Approve_a_delete_removes_the_item_and_its_file_and_erases_the_request()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        OneRequestRepository requests = new(Request(ChangeType.Delete, 5, null));

        await Service(requests).ApproveAsync(1);

        Assert.Empty(_media.Items);
        Assert.False(_files.Exists("old.png"));
        Assert.True(requests.Deleted);
    }

    // Rules of the review service

    [Fact]
    public async Task Only_the_main_admin_may_approve()
    {
        _files.Seed("new.png");
        OneRequestRepository requests = new(Request(ChangeType.Create, null, Payload("new.png")));

        await Assert.ThrowsAsync<NotAllowedException>(() => Service(requests, new FakeCurrentUser()).ApproveAsync(1));

        Assert.Empty(_media.Items);
        Assert.False(requests.Deleted);
    }

    [Fact]
    public async Task A_returned_request_cannot_be_approved()
    {
        _files.Seed("new.png");
        ChangeRequest returned = Request(ChangeType.Create, null, Payload("new.png"));
        returned.Status = ChangeStatus.Returned;
        OneRequestRepository requests = new(returned);

        await Assert.ThrowsAsync<ValidationFailedException>(() => Service(requests).ApproveAsync(1));

        Assert.Empty(_media.Items);
        Assert.False(requests.Deleted);
    }

    [Fact]
    public async Task When_the_change_cannot_be_applied_the_request_is_kept()
    {
        // A create without a payload is refused by the applier. Change first, erase second: the request stays.
        OneRequestRepository requests = new(Request(ChangeType.Create, null, null));

        await Assert.ThrowsAsync<ValidationFailedException>(() => Service(requests).ApproveAsync(1));

        Assert.Empty(_media.Items);
        Assert.False(requests.Deleted);
    }

    [Fact]
    public async Task Approving_again_after_the_erase_failed_is_safe()
    {
        _files.Seed("new.png");
        FirstDeleteFailsRepository requests = new(Request(ChangeType.Create, null, Payload("new.png")));
        ChangeRequestReviewService service = Service(requests);

        // First try: the item is published, then erasing the request fails.
        await Assert.ThrowsAsync<DataAccessException>(() => service.ApproveAsync(1));
        Assert.False(requests.Deleted);

        // Second try: still one item, and now the request is erased.
        await service.ApproveAsync(1);

        Assert.Single(_media.Items);
        Assert.True(requests.Deleted);
    }

    // Helpers

    // DI by hand: the real service and applier get fake repositories.
    private ChangeRequestReviewService Service(IChangeRequestRepository requests, ICurrentUser? user = null) =>
        new(requests,
            new ChangeRequestApplierRegistry([new MediaChangeRequestApplier(_media, _files)]),
            _files,
            user ?? new AdminUser());

    private static ChangeRequest Request(ChangeType type, int? targetId, string? payload) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = type,
        TargetId = targetId,
        PayloadJson = payload,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = RequestTime
    };

    // null = the update keeps the current file (no file fields at all).
    private static string Payload(string? storedFileName) => JsonSerializer.Serialize(
        new MediaSubmission
        {
            TechnologyTypes = ["Cultivation"],
            Title = new LocalizedText("en", "es", "fr"),
            MediaType = storedFileName is null ? null : MediaType.Image,
            StoredFileName = storedFileName,
            OriginalFileName = storedFileName is null ? null : "original.png",
            ContentType = storedFileName is null ? null : "image/png"
        },
        ChangeRequestJson.Options);

    // The data server is down for the first erase only.
    private class FirstDeleteFailsRepository(ChangeRequest request) : IChangeRequestRepository
    {
        private int _deleteCalls;
        public bool Deleted { get; private set; }

        public Task<ChangeRequest> GetSingleAsync(int id) => Task.FromResult(request);

        public Task DeleteAsync(int id)
        {
            _deleteCalls++;
            if (_deleteCalls == 1)
            {
                throw new DataAccessException("The data server is down.", new Exception());
            }

            Deleted = true;
            return Task.CompletedTask;
        }

        public Task<ChangeRequest> CreateAsync(ChangeRequest newRequest) => throw new NotImplementedException();
        public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) => throw new NotImplementedException();
        public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) => throw new NotImplementedException();
    }
}