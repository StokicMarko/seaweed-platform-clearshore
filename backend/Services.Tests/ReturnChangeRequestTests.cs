using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

public class ReturnChangeRequestTests   // Arrange, Act, Assert, same style as DeclineChangeRequestTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);
    private readonly RecordingFileRepository _files = new();

    [Fact]
    public async Task Refuses_a_delete_request()
    {
        // The item is still published, so only the delete rule can be the reason for the refusal.
        StatusRecordingRequestRepository requests = new(Request(ChangeType.Delete, 5, null));

        await AssertRefused(requests, new PublishedMediaRepository(Item("old.png", RequestTime.AddHours(-1))));
    }

    [Theory]
    [InlineData(ChangeType.Create, null)]
    [InlineData(ChangeType.Update, 5)]
    public async Task Returns_an_unapplied_create_or_update(ChangeType type, int? targetId)
    {
        StatusRecordingRequestRepository requests = new(Request(type, targetId, Payload("new.png")));
        PublishedMediaRepository media = new(Item("old.png", RequestTime.AddHours(-1)));

        ChangeRequest returned = await Service(requests, media).ReturnAsync(1);

        Assert.Equal(ChangeStatus.Returned, returned.Status);
        Assert.Equal([ChangeStatus.Returned], requests.StatusUpdates);
        Assert.Empty(_files.Deleted);
    }

    [Theory]
    [InlineData(ChangeType.Create, null)]
    [InlineData(ChangeType.Update, 5)]
    public async Task Refuses_when_the_new_file_is_published(ChangeType type, int? targetId)
    {
        StatusRecordingRequestRepository requests = new(Request(type, targetId, Payload("new.png")));

        await AssertRefused(requests, new PublishedMediaRepository(Item("new.png", RequestTime)));
    }

    [Fact]
    public async Task Refuses_an_applied_update_that_kept_the_file()
    {
        StatusRecordingRequestRepository requests = new(Request(ChangeType.Update, 5, Payload(null)));

        await AssertRefused(requests, new PublishedMediaRepository(Item("old.png", RequestTime.AddMinutes(5))));
    }

    // Refused means: validation error, no status written, no file deleted.
    private async Task AssertRefused(StatusRecordingRequestRepository requests, PublishedMediaRepository media)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() => Service(requests, media).ReturnAsync(1));

        Assert.Empty(requests.StatusUpdates);
        Assert.Empty(_files.Deleted);
    }

    // DI by hand: the real service and applier get fake repositories.
    private ChangeRequestReviewService Service(StatusRecordingRequestRepository requests, PublishedMediaRepository media) =>
        new(requests,
            new ChangeRequestApplierRegistry([new MediaChangeRequestApplier(media, _files)]),
            _files,
            new AdminUser());

    private static ChangeRequest Request(ChangeType type, int? targetId, string? payload) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = type,
        TargetId = targetId,
        PayloadJson = payload,
        Status = ChangeStatus.Pending,
        CreatedAt = RequestTime
    };

    private static string Payload(string? storedFileName) => JsonSerializer.Serialize(
        new MediaSubmission
        {
            TechnologyTypes = ["Cultivation"],
            Title = new LocalizedText("a", "b", "c"),
            StoredFileName = storedFileName
        },
        ChangeRequestJson.Options);

    private static Media Item(string storedFileName, DateTimeOffset updatedAt) => new()
    {
        Id = 5,
        Title = new LocalizedText("a", "b", "c"),
        OriginalFileName = "photo.png",
        StoredFileName = storedFileName,
        ContentType = "image/png",
        UpdatedAt = updatedAt
    };
}