using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

public class DeclineChangeRequestTests //Arrange, Act, Assert: prepare the data, call Decline, check the result.
                                        //AssertRefused, Service, Request, Payload and Item are helpers, so we don't repeat the setup (reuse).
{
    private static readonly DateTimeOffset RequestTime = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);
    private readonly RecordingFileRepository _files = new();

    [Theory] //runs test onr for eacg
    [InlineData(ChangeType.Create, null)]
    [InlineData(ChangeType.Update, 5)]
    public async Task Refuses_when_the_new_file_is_published(ChangeType type, int? targetId)
    {
        OneRequestRepository requests = new(Request(type, targetId, Payload("new.png")));

        await AssertRefused(requests, new PublishedMediaRepository(Item("new.png", RequestTime)));
    }

    [Fact] //one test
    public async Task Refuses_an_applied_update_that_kept_the_file()
    {
        OneRequestRepository requests = new(Request(ChangeType.Update, 5, Payload(null)));

        await AssertRefused(requests, new PublishedMediaRepository(Item("old.png", RequestTime.AddMinutes(5))));
    }

    [Fact]
    public async Task Refuses_a_delete_when_the_item_is_gone()
    {
        OneRequestRepository requests = new(Request(ChangeType.Delete, 5, null));

        await AssertRefused(requests, new PublishedMediaRepository());
    }

    [Fact]
    public async Task Declines_an_unapplied_update_and_deletes_its_new_file()
    {
        OneRequestRepository requests = new(Request(ChangeType.Update, 5, Payload("new.png")));
        PublishedMediaRepository media = new(Item("old.png", RequestTime.AddHours(-1)));

        await Service(requests, media).DeclineAsync(1);

        Assert.True(requests.Deleted);
        Assert.Equal(["new.png"], _files.Deleted);
    }

    [Fact]
    public async Task Declines_an_unapplied_update_that_kept_the_file()
    {
        OneRequestRepository requests = new(Request(ChangeType.Update, 5, Payload(null)));
        PublishedMediaRepository media = new(Item("old.png", RequestTime.AddHours(-1)));

        await Service(requests, media).DeclineAsync(1);

        Assert.True(requests.Deleted);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task A_broken_payload_does_not_block_decline()
    {
        OneRequestRepository requests = new(Request(ChangeType.Create, null, "not json"));

        await Service(requests, new PublishedMediaRepository()).DeclineAsync(1);

        Assert.True(requests.Deleted);
    }

    // Refused means: error, request kept, no file deleted.
    private async Task AssertRefused(OneRequestRepository requests, PublishedMediaRepository media)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() => Service(requests, media).DeclineAsync(1));

        Assert.False(requests.Deleted);
        Assert.Empty(_files.Deleted);
    }

    // DI by hand: the real service and applier get fake repositories.
    private ChangeRequestReviewService Service(OneRequestRepository requests, PublishedMediaRepository media) =>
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