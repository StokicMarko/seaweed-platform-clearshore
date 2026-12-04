using System.Text;
using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// Unit tests for the resubmit rules, with fakes instead of Java and the database.
public class MediaResubmitTests
{
    private readonly FakeMyRequestsRepository _mine = new();
    private readonly DeleteTrackingFileRepository _files = new();

    // A request that already has its own uploaded file, "old-upload.png".
    private static ChangeRequest Request(
        ChangeStatus status = ChangeStatus.Returned,
        ChangeType type = ChangeType.Create,
        int owner = 7) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = type,
        Status = status,
        RequestedBy = owner,
        PayloadJson = JsonSerializer.Serialize(new MediaSubmission
        {
            TechnologyTypes = ["Cultivation"],
            Title = new LocalizedText("old", "viejo", "ancien"),
            MediaType = MediaType.Image,
            StoredFileName = "old-upload.png",
            OriginalFileName = "photo.png",
            ContentType = "image/png"
        }, ChangeRequestJson.Options)
    };

    // Builds the service by hand, the same injection DI does in the app.
    private MediaResubmitService ServiceFor(ChangeRequest stored)
    {
        MediaUploadOptions options = new()
        {
            Rules = { [MediaType.Image] = new MediaFileRule { AllowedExtensions = [".png"], MaxBytes = 1_000_000 } }
        };

        MyRequestsService myRequests = new(
            _mine,
            new SingleRequestRepository(stored),
            new ChangeRequestApplierRegistry(
                [new MediaChangeRequestApplier(new FakeMediaRepository(), _files)]),
            _files,
            new FakeCurrentUser());

        return new MediaResubmitService(
            new ReturnedRequestGuard(myRequests), _mine, new FakeTechnologyRepository(), _files,
            new MediaFileValidator(Options.Create(options)));
    }

    private static UpdateMediaCommand Fixed(bool withNewFile = false)
    {
        UpdateMediaCommand command = new()
        {
            TechnologyTypes = ["Cultivation"],
            Title = new LocalizedText("Fixed", "Corregido", "Corrigé")
        };

        if (withNewFile)
        {
            command.Content = new MemoryStream(Encoding.UTF8.GetBytes("x"));
            command.FileName = "better.png";
            command.Length = 1;
        }

        return command;
    }

    private MediaSubmission SavedSubmission() =>
        JsonSerializer.Deserialize<MediaSubmission>(_mine.SavedPayload!, ChangeRequestJson.Options)!;

    [Fact]
    public async Task Without_a_new_file_the_old_file_is_kept_and_status_is_pending()
    {
        await ServiceFor(Request()).ResubmitAsync(1, Fixed(), default);

        Assert.Equal(ChangeStatus.Pending, _mine.SavedStatus);
        Assert.Equal("Fixed", SavedSubmission().Title.En);
        Assert.Equal("old-upload.png", SavedSubmission().StoredFileName);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task A_new_file_replaces_the_old_one()
    {
        await ServiceFor(Request()).ResubmitAsync(1, Fixed(withNewFile: true), default);

        Assert.Equal("new-stored.png", SavedSubmission().StoredFileName);
        Assert.Equal(["old-upload.png"], _files.Deleted);
    }

    [Fact]
    public async Task If_saving_fails_only_the_new_file_is_deleted()
    {
        _mine.FailOnUpdate = true;

        await Assert.ThrowsAsync<DataAccessException>(
            () => ServiceFor(Request()).ResubmitAsync(1, Fixed(withNewFile: true), default));

        Assert.Equal(["new-stored.png"], _files.Deleted);
    }

    // One test method, run once for each case that must be refused.
    [Theory]
    [InlineData(ChangeStatus.Pending, ChangeType.Create)]
    [InlineData(ChangeStatus.Returned, ChangeType.Delete)]
    public async Task A_request_that_cannot_be_edited_is_refused(ChangeStatus status, ChangeType type)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(status, type)).ResubmitAsync(1, Fixed(withNewFile: true), default));

        Assert.Null(_mine.SavedPayload);
        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Someone_elses_request_cannot_be_resubmitted()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => ServiceFor(Request(owner: 8)).ResubmitAsync(1, Fixed(), default));

        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task Invalid_input_stores_nothing()
    {
        UpdateMediaCommand command = Fixed(withNewFile: true);
        command.Title = null;

        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request()).ResubmitAsync(1, command, default));

        Assert.Empty(_files.Saved);
        Assert.Null(_mine.SavedPayload);
    }
}