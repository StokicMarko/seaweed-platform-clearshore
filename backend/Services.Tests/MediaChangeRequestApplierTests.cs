using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

// Arrange, Act, Assert: prepare the data, call the applier, check the result.
// The tests talk to the applier only through IChangeRequestApplier and use fakes for the repositories (D in SOLID),
// so they keep passing when #183 moves code out of the applier. Only CreateApplier() may need a change then.
public class MediaChangeRequestApplierTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryMediaRepository _media = new();
    private readonly InMemoryFileRepository _files = new();
    private readonly IChangeRequestApplier _applier;

    public MediaChangeRequestApplierTests()
    {
        _applier = CreateApplier();
    }

    // The ONE place that knows which class is built. Change only this if the applier is rebuilt after the move.
    private IChangeRequestApplier CreateApplier() => new MediaChangeRequestApplier(_media, _files);

    // Apply: create, update, delete

    [Fact]
    public async Task Create_publishes_the_new_item()
    {
        _files.Seed("new.png");

        await _applier.ApplyAsync(Request(ChangeType.Create, null, Payload("new.png")), CancellationToken.None);

        Media created = Assert.Single(_media.Items);
        Assert.Equal("new.png", created.StoredFileName);
        Assert.Equal("original.png", created.OriginalFileName);
        Assert.Equal("image/png", created.ContentType);
        Assert.Equal(MediaType.Image, created.MediaType);
        Assert.Equal(new LocalizedText("en", "es", "fr"), created.Title);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_with_a_new_file_changes_the_item_and_deletes_the_old_file()
    {
        Media item = _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        _files.Seed("new.png");

        await _applier.ApplyAsync(Request(ChangeType.Update, 5, Payload("new.png")), CancellationToken.None);

        Assert.Equal("new.png", item.StoredFileName);
        Assert.Equal(new LocalizedText("en", "es", "fr"), item.Title);
        Assert.False(_files.Exists("old.png"));
        Assert.True(_files.Exists("new.png"));
    }

    [Fact]
    public async Task Update_that_keeps_the_file_changes_the_text_and_deletes_nothing()
    {
        Media item = _media.Seed("old.png", id: 5);
        _files.Seed("old.png");

        await _applier.ApplyAsync(Request(ChangeType.Update, 5, Payload(null)), CancellationToken.None);

        Assert.Equal("old.png", item.StoredFileName);
        Assert.Equal(new LocalizedText("en", "es", "fr"), item.Title);
        Assert.True(_files.Exists("old.png"));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Delete_removes_the_item_and_its_file()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");

        await _applier.ApplyAsync(Request(ChangeType.Delete, 5, null), CancellationToken.None);

        Assert.Empty(_media.Items);
        Assert.False(_files.Exists("old.png"));
    }

    [Fact]
    public async Task Delete_still_succeeds_when_the_file_cannot_be_deleted()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        _files.FailOnDelete = true;

        await _applier.ApplyAsync(Request(ChangeType.Delete, 5, null), CancellationToken.None);

        // The row is gone. A failed file cleanup must not fail the approval.
        Assert.Empty(_media.Items);
        Assert.Equal(new[] { "old.png" }, _files.DeleteAttempts);
    }

    // Approving the same request again is safe

    [Fact]
    public async Task Create_twice_gives_one_item()
    {
        _files.Seed("new.png");
        ChangeRequest request = Request(ChangeType.Create, null, Payload("new.png"));

        await _applier.ApplyAsync(request, CancellationToken.None);
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Single(_media.Items);
        Assert.True(_files.Exists("new.png"));
    }

    [Fact]
    public async Task Update_twice_keeps_the_new_file()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        _files.Seed("new.png");
        ChangeRequest request = Request(ChangeType.Update, 5, Payload("new.png"));

        await _applier.ApplyAsync(request, CancellationToken.None);
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Equal("new.png", Assert.Single(_media.Items).StoredFileName);
        Assert.True(_files.Exists("new.png"));
        Assert.Equal(new[] { "old.png" }, _files.DeleteAttempts);
    }

    [Fact]
    public async Task Delete_twice_does_not_throw()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");
        ChangeRequest request = Request(ChangeType.Delete, 5, null);

        await _applier.ApplyAsync(request, CancellationToken.None);
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Empty(_media.Items);
        Assert.Equal(new[] { "old.png" }, _files.DeleteAttempts);
    }

    // Decline cleanup

    [Theory]
    [InlineData(ChangeType.Create, null)]
    [InlineData(ChangeType.Update, 5)]
    public async Task Cleanup_deletes_the_uploaded_file(ChangeType type, int? targetId)
    {
        _files.Seed("new.png");

        await _applier.CleanupAsync(Request(type, targetId, Payload("new.png")), CancellationToken.None);

        Assert.False(_files.Exists("new.png"));
    }

    [Fact]
    public async Task Cleanup_of_an_update_that_keeps_the_file_deletes_nothing()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");

        await _applier.CleanupAsync(Request(ChangeType.Update, 5, Payload(null)), CancellationToken.None);

        Assert.True(_files.Exists("old.png"));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_of_a_delete_request_deletes_nothing()
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");

        await _applier.CleanupAsync(Request(ChangeType.Delete, 5, null), CancellationToken.None);

        Assert.True(_files.Exists("old.png"));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_does_not_fail_when_the_file_is_already_gone()
    {
        // "new.png" was never seeded, so the file server answers NotFound.
        await _applier.CleanupAsync(Request(ChangeType.Create, null, Payload("new.png")), CancellationToken.None);

        Assert.Equal(new[] { "new.png" }, _files.DeleteAttempts);
    }

    // Broken payload

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task Apply_with_a_broken_payload_is_refused_and_changes_nothing(string? brokenPayload)
    {
        _media.Seed("old.png", id: 5);
        _files.Seed("old.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(ChangeType.Create, null, brokenPayload), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(ChangeType.Update, 5, brokenPayload), CancellationToken.None));

        Assert.Equal("old.png", Assert.Single(_media.Items).StoredFileName);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Create_without_file_information_is_refused_and_creates_nothing()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(ChangeType.Create, null, Payload(null)), CancellationToken.None));

        Assert.Empty(_media.Items);
    }

    [Fact]
    public async Task Update_with_half_of_the_file_information_is_refused_and_changes_nothing()
    {
        Media item = _media.Seed("old.png", id: 5);
        string half = JsonSerializer.Serialize(
            new MediaSubmission
            {
                TechnologyTypes = ["Cultivation"],
                Title = new LocalizedText("en", "es", "fr"),
                StoredFileName = "new.png" // the other three file fields are missing
            },
            ChangeRequestJson.Options);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(ChangeType.Update, 5, half), CancellationToken.None));

        Assert.Equal("old.png", item.StoredFileName);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ this is not json")]
    public async Task Cleanup_with_a_broken_payload_does_not_throw_and_deletes_nothing(string? brokenPayload)
    {
        // A broken payload must not stop the admin from declining.
        await _applier.CleanupAsync(Request(ChangeType.Create, null, brokenPayload), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    // Helpers, so the setup is not repeated

    private static ChangeRequest Request(ChangeType type, int? targetId, string? payloadJson) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.Media,
        Type = type,
        TargetId = targetId,
        PayloadJson = payloadJson,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = RequestTime
    };

    // Written with the same JSON settings the submitter uses.
    // storedFileName null = the staff member kept the current file (no file fields at all).
    private static string Payload(string? storedFileName) =>
        JsonSerializer.Serialize(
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
}