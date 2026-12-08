using System.Text;
using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// Unit tests for the country resubmit rules, with fakes instead of Java and the database.
public class CountryResubmitServiceTests
{
    private const int Me = 7;
    private static readonly LocalizedText OldInfo = new("old en", "old es", "old fr");
    private static readonly LocalizedText NewInfo = new("new en", "new es", "new fr");

    private readonly FakeMyRequestsRepository _mine = new();
    private readonly DeleteTrackingFileRepository _files = new();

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

    // What the returned request proposed last time.
    private static CountryDeploymentSubmission WithUpload() => new()
    {
        KilometersOfMesh = 5m, NumberOfDevices = 2, Info = OldInfo,
        PhotoStoredFileName = "old-upload.png", PhotoOriginalFileName = "photo.png", PhotoContentType = "image/png"
    };

    // The proposal kept the published photo: only the stored name, no upload fields.
    private static CountryDeploymentSubmission WithPublishedPhoto() => new()
    {
        KilometersOfMesh = 5m, NumberOfDevices = 2, Info = OldInfo, PhotoStoredFileName = "published.png"
    };

    private static ChangeRequest Request(
        CountryDeploymentSubmission previous,
        ChangeStatus status = ChangeStatus.Returned,
        ChangeType type = ChangeType.Update,
        ChangeTarget target = ChangeTarget.CountryDeployment,
        int owner = Me) => new()
    {
        Id = 1,
        TargetType = target,
        TargetId = 3,
        Type = type,
        Status = status,
        RequestedBy = owner,
        PayloadJson = JsonSerializer.Serialize(previous, ChangeRequestJson.Options)
    };

    // Builds the service by hand, the same injection DI does in the app.
    private CountryResubmitService ServiceFor(ChangeRequest stored)
    {
        MediaUploadOptions options = new()
        {
            Rules =
            {
                [MediaType.Image] = new MediaFileRule { AllowedExtensions = [".png", ".jpg"], MaxBytes = 1_000_000 },
                [MediaType.Video] = new MediaFileRule { AllowedExtensions = [".mp4"], MaxBytes = 1_000_000 }
            }
        };

        return new CountryResubmitService(
            new ReturnedRequestGuard(new FakeMyRequests(stored)),
            _mine,
            _files,
            new MediaFileValidator(Options.Create(options)));
    }

    private static UpdateCountryCommand Fixed(bool keepPhoto = false, string? newFile = null)
    {
        UpdateCountryCommand command = new()
        {
            KilometersOfMesh = 12.5m,
            NumberOfDevices = 3,
            Info = NewInfo,
            KeepPhoto = keepPhoto
        };

        if (newFile is not null)
        {
            command.Content = new MemoryStream(Encoding.UTF8.GetBytes("x"));
            command.FileName = newFile;
            command.Length = 1;
            command.ContentType = "image/png";
        }

        return command;
    }

    private CountryDeploymentSubmission Saved() =>
        JsonSerializer.Deserialize<CountryDeploymentSubmission>(_mine.SavedPayload!, ChangeRequestJson.Options)!;

    [Fact]
    public async Task The_new_values_are_saved_and_the_status_is_pending()
    {
        await ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(keepPhoto: true), default);

        Assert.Equal(ChangeStatus.Pending, _mine.SavedStatus);
        Assert.Equal(12.5m, Saved().KilometersOfMesh);
        Assert.Equal(3, Saved().NumberOfDevices);
        Assert.Equal(NewInfo, Saved().Info);
    }

    [Fact]
    public async Task Keep_copies_the_upload_of_the_returned_request_and_deletes_nothing()
    {
        await ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(keepPhoto: true), default);

        Assert.Equal("old-upload.png", Saved().PhotoStoredFileName);
        Assert.Equal("photo.png", Saved().PhotoOriginalFileName);
        Assert.Equal("image/png", Saved().PhotoContentType);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task Keep_of_a_published_photo_stays_a_plain_stored_name_and_deletes_nothing()
    {
        await ServiceFor(Request(WithPublishedPhoto())).ResubmitAsync(1, Fixed(keepPhoto: true), default);

        Assert.Equal("published.png", Saved().PhotoStoredFileName);
        Assert.Null(Saved().PhotoOriginalFileName);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task A_new_file_replaces_the_old_upload_and_the_old_upload_is_deleted()
    {
        await ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(newFile: "better.png"), default);

        Assert.Equal("new-stored.png", Saved().PhotoStoredFileName);
        Assert.Equal("better.png", Saved().PhotoOriginalFileName);
        Assert.Equal("image/png", Saved().PhotoContentType);
        Assert.Equal(["old-upload.png"], _files.Deleted);
    }

    [Fact]
    public async Task A_new_file_never_deletes_the_published_photo()
    {
        await ServiceFor(Request(WithPublishedPhoto())).ResubmitAsync(1, Fixed(newFile: "better.png"), default);

        Assert.Equal("new-stored.png", Saved().PhotoStoredFileName);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task A_new_file_wins_over_keep()
    {
        await ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(keepPhoto: true, newFile: "better.png"), default);

        Assert.Equal("new-stored.png", Saved().PhotoStoredFileName);
        Assert.Equal(["old-upload.png"], _files.Deleted);
    }

    [Fact]
    public async Task Removing_the_photo_saves_no_photo_and_deletes_the_old_upload()
    {
        await ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(), default);

        Assert.Null(Saved().PhotoStoredFileName);
        Assert.Null(Saved().PhotoOriginalFileName);
        Assert.Null(Saved().PhotoContentType);
        Assert.Equal(["old-upload.png"], _files.Deleted);
    }

    [Fact]
    public async Task Removing_a_published_photo_saves_no_photo_and_deletes_nothing()
    {
        await ServiceFor(Request(WithPublishedPhoto())).ResubmitAsync(1, Fixed(), default);

        Assert.Null(Saved().PhotoStoredFileName);
        Assert.Empty(_files.Deleted);
    }

    [Fact]
    public async Task If_saving_fails_only_the_new_file_is_deleted()
    {
        _mine.FailOnUpdate = true;

        await Assert.ThrowsAsync<DataAccessException>(
            () => ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(newFile: "better.png"), default));

        Assert.Equal(["new-stored.png"], _files.Deleted); // the old upload stays
    }

    // One test method, run once for each case that must be refused.
    [Theory]
    [InlineData(ChangeStatus.Pending, ChangeType.Update, ChangeTarget.CountryDeployment)]
    [InlineData(ChangeStatus.Returned, ChangeType.Delete, ChangeTarget.CountryDeployment)]
    [InlineData(ChangeStatus.Returned, ChangeType.Update, ChangeTarget.Media)]
    public async Task A_request_that_cannot_be_edited_here_is_refused(
        ChangeStatus status, ChangeType type, ChangeTarget target)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(WithUpload(), status, type, target))
                .ResubmitAsync(1, Fixed(newFile: "better.png"), default));

        Assert.Null(_mine.SavedPayload);
        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Someone_elses_request_cannot_be_resubmitted()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => ServiceFor(Request(WithUpload(), owner: 8)).ResubmitAsync(1, Fixed(), default));

        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task Values_that_break_the_rules_store_nothing()
    {
        UpdateCountryCommand command = Fixed(newFile: "better.png");
        command.KilometersOfMesh = -1m;

        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(WithUpload())).ResubmitAsync(1, command, default));

        Assert.Empty(_files.Saved);
        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task Info_text_in_only_some_languages_is_refused()
    {
        UpdateCountryCommand command = Fixed(keepPhoto: true);
        command.Info = new LocalizedText("only english", "", "");

        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(WithUpload())).ResubmitAsync(1, command, default));

        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task A_photo_that_is_not_an_image_is_refused_and_stores_nothing()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(WithUpload())).ResubmitAsync(1, Fixed(newFile: "clip.mp4"), default));

        Assert.Empty(_files.Saved);
        Assert.Null(_mine.SavedPayload);
    }
}