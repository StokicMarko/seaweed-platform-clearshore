using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// The shared resubmit checks, tested alone (no media service, no files).
public class ReturnedRequestGuardTests
{
    private const int Me = 7;

    // Same owner rule as MyRequestsService.GetSingleAsync, without any repository.
    private class FakeMyRequests(ChangeRequest stored) : IMyRequestsService
    {
        public Task<ChangeRequest> GetSingleAsync(int id) =>
            stored.RequestedBy == Me
                ? Task.FromResult(stored)
                : throw new NotFoundException($"Change request {id} not found.");

        public Task<List<ChangeRequest>> GetManyAsync() => throw new NotSupportedException();
        public Task<RequestFile> GetFileAsync(int id, string storedFileName) => throw new NotSupportedException();
        public Task CopyFileToAsync(int id, string storedFileName, Stream destination,
            CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private static ChangeRequest Request(
        ChangeStatus status = ChangeStatus.Returned,
        ChangeType type = ChangeType.Update,
        ChangeTarget target = ChangeTarget.Media,
        int owner = Me) => new()
    {
        Id = 1, TargetType = target, Type = type, Status = status, RequestedBy = owner
    };

    private static ReturnedRequestGuard GuardFor(ChangeRequest stored) => new(new FakeMyRequests(stored));

    [Theory]
    [InlineData(ChangeTarget.Media)]
    [InlineData(ChangeTarget.News)]
    [InlineData(ChangeTarget.CountryDeployment)]
    public async Task Returns_my_returned_request_of_the_expected_target(ChangeTarget target)
    {
        ChangeRequest stored = Request(target: target);

        ChangeRequest result = await GuardFor(stored).GetEditableAsync(1, target);

        Assert.Same(stored, result);
    }

        [Fact]
        public async Task Refuses_a_request_that_is_not_returned()
        {
            ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(
                () => GuardFor(Request(ChangeStatus.Pending)).GetEditableAsync(1, ChangeTarget.Media));

            Assert.Equal(["Only a returned request can be edited."], error.Errors);
        }

    [Fact]
    public async Task Refuses_a_delete_request()
    {
        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(
            () => GuardFor(Request(type: ChangeType.Delete)).GetEditableAsync(1, ChangeTarget.Media));

        Assert.Equal(["A delete request has nothing to edit."], error.Errors);
    }

            [Theory]
            [InlineData(ChangeTarget.News, ChangeTarget.Media, "media")]
            [InlineData(ChangeTarget.Media, ChangeTarget.News, "news")]
            [InlineData(ChangeTarget.Media, ChangeTarget.CountryDeployment, "country")]
            public async Task Refuses_another_target_type(ChangeTarget stored, ChangeTarget expected, string word)
            {
                ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(
                    () => GuardFor(Request(target: stored)).GetEditableAsync(1, expected));

                Assert.Equal([$"Only a {word} request can be edited here."], error.Errors);
            }

    [Fact]
    public async Task Refuses_someone_elses_request()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => GuardFor(Request(owner: 8)).GetEditableAsync(1, ChangeTarget.Media));
    }
}