using System.Text.Json;
using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// Unit tests - My requests read rules.
// Pattern: Arrange (prepare), Act (call the method), Assert (check the result).
public class MyRequestsServiceTests
{
    private const int Me = 7;          // the id of FakeCurrentUser
    private const int SomeoneElse = 8;

    // A pending media request with one uploaded file.
    private static ChangeRequest RequestBy(int userId) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = ChangeType.Create,
        Status = ChangeStatus.Pending,
        RequestedBy = userId,
        PayloadJson = JsonSerializer.Serialize(new MediaSubmission
        {
            TechnologyTypes = ["Cultivation"],
            Title = new LocalizedText("a", "b", "c"),
            MediaType = MediaType.Image,
            StoredFileName = "stored.png",
            OriginalFileName = "photo.png",
            ContentType = "image/png"
        }, ChangeRequestJson.Options)
    };

    // Builds the service by hand: the same injection that DI does in the app.
    // The real registry and media applier are used, only the data access is fake.
    private static MyRequestsService ServiceFor(ChangeRequest stored, FakeMyRequestsRepository? mine = null) =>
        new(
            mine ?? new FakeMyRequestsRepository(),
            new SingleRequestRepository(stored),
            new ChangeRequestApplierRegistry(
                [new MediaChangeRequestApplier(new FakeMediaRepository(), new FakeFileRepository())]),
            new FakeFileRepository(),
            new FakeCurrentUser());

    [Fact]
    public async Task List_asks_only_for_the_current_users_requests()
    {
        FakeMyRequestsRepository mine = new();

        await ServiceFor(RequestBy(Me), mine).GetManyAsync();

        Assert.Equal(Me, mine.AskedFor);
    }

    [Fact]
    public async Task My_own_request_can_be_opened()
    {
        ChangeRequest request = await ServiceFor(RequestBy(Me)).GetSingleAsync(1);

        Assert.Equal(1, request.Id);
    }

    [Fact]
    public async Task Someone_elses_request_is_not_found()
    {
        MyRequestsService service = ServiceFor(RequestBy(SomeoneElse));

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetSingleAsync(1));
    }

    [Fact]
    public async Task A_file_of_my_request_can_be_opened()
    {
        RequestFile file = await ServiceFor(RequestBy(Me)).GetFileAsync(1, "stored.png");

        Assert.Equal("image/png", file.ContentType);
    }

    [Fact]
    public async Task A_file_of_someone_elses_request_is_not_found()
    {
        MyRequestsService service = ServiceFor(RequestBy(SomeoneElse));

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetFileAsync(1, "stored.png"));
    }

    [Fact]
    public async Task A_file_that_is_not_part_of_the_request_is_not_found()
    {
        MyRequestsService service = ServiceFor(RequestBy(Me));

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetFileAsync(1, "other.png"));
    }
}