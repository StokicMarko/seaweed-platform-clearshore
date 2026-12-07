using System.Text.Json;
using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// The tests talk to the applier only through IChangeRequestApplier and use fakes for the repositories (D in SOLID).
public class CountryChangeRequestApplierTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private static readonly LocalizedText OldInfo = new("old en", "old es", "old fr");
    private static readonly LocalizedText NewInfo = new("new en", "new es", "new fr");

    private readonly InMemoryCountryRepository _countries = new();
    private readonly InMemoryFileRepository _files = new();
    private readonly IChangeRequestApplier _applier;

    public CountryChangeRequestApplierTests()
    {
        _applier = new CountryChangeRequestApplier(_countries, _files);
    }

    // Apply

    [Fact]
    public async Task Replacing_the_photo_updates_the_country_and_deletes_the_old_file()
    {
        int id = SeedWithPhoto("old.png");

        await _applier.ApplyAsync(Request(id, Payload(12.5m, 3, "new.png", "mine.png", "image/png")), CancellationToken.None);

        CountryDeployment country = await Single(id);
        Assert.Equal(12.5m, country.KilometersOfMesh);
        Assert.Equal(3, country.NumberOfDevices);
        Assert.Equal("new.png", country.PhotoStoredFileName);
        Assert.Equal(NewInfo, country.Info);
        Assert.Equal(["old.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Keeping_the_photo_updates_the_country_and_deletes_no_file()
    {
        int id = SeedWithPhoto("old.png");

        // Keep = the payload carries the current stored name and no upload fields.
        await _applier.ApplyAsync(Request(id, Payload(12.5m, 3, "old.png")), CancellationToken.None);

        CountryDeployment country = await Single(id);
        Assert.Equal("old.png", country.PhotoStoredFileName);
        Assert.Equal(12.5m, country.KilometersOfMesh);
        Assert.Empty(_files.DeleteAttempts);
        Assert.True(_files.Exists("old.png"));
    }

    [Fact]
    public async Task Removing_the_photo_leaves_no_photo_and_deletes_the_old_file()
    {
        int id = SeedWithPhoto("old.png");

        await _applier.ApplyAsync(Request(id, Payload(12.5m, 3, null)), CancellationToken.None);

        Assert.Null((await Single(id)).PhotoStoredFileName);
        Assert.Equal(["old.png"], _files.DeleteAttempts);
        Assert.False(_files.Exists("old.png"));
    }

    [Fact]
    public async Task Adding_a_first_photo_deletes_nothing()
    {
        int id = _countries.Seed("DK", 0m, 0, null, new LocalizedText("", "", "")).Id;

        await _applier.ApplyAsync(Request(id, Payload(5m, 1, "new.png", "mine.png", "image/png")), CancellationToken.None);

        Assert.Equal("new.png", (await Single(id)).PhotoStoredFileName);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Approving_twice_deletes_the_old_file_only_once()
    {
        int id = SeedWithPhoto("old.png");
        ChangeRequest request = Request(id, Payload(12.5m, 3, "new.png", "mine.png", "image/png"));

        await _applier.ApplyAsync(request, CancellationToken.None);
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Equal("new.png", (await Single(id)).PhotoStoredFileName);
        Assert.Equal(["old.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task A_failing_file_delete_does_not_fail_the_approval()
    {
        int id = SeedWithPhoto("old.png");
        _files.FailOnDelete = true;

        await _applier.ApplyAsync(Request(id, Payload(12.5m, 3, null)), CancellationToken.None);

        // The country is already changed; a leftover file is only unused space.
        Assert.Null((await Single(id)).PhotoStoredFileName);
    }

    [Theory]
    [InlineData(ChangeType.Create)]
    [InlineData(ChangeType.Delete)]
    public async Task Only_editing_a_country_is_supported(ChangeType type)
    {
        int id = SeedWithPhoto("old.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(id, Payload(12.5m, 3, "old.png"), type), CancellationToken.None));

        Assert.Equal(1m, (await Single(id)).KilometersOfMesh);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task Apply_with_a_broken_payload_is_refused_and_changes_nothing(string? broken)
    {
        int id = SeedWithPhoto("old.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(id, broken), CancellationToken.None));

        Assert.Equal(1m, (await Single(id)).KilometersOfMesh);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Apply_without_a_target_id_is_refused()
    {
        ChangeRequest request = Request(1, Payload(12.5m, 3, null));
        request.TargetId = null;

        await Assert.ThrowsAsync<ValidationFailedException>(() => _applier.ApplyAsync(request, CancellationToken.None));
    }

    [Theory]
    [InlineData(-1, 3)]
    [InlineData(1000000, 3)]
    [InlineData(12.555, 3)]
    [InlineData(5, -1)]
    public async Task Apply_with_values_that_break_the_rules_is_refused_and_changes_nothing(
        double kilometers, int devices)
    {
        int id = SeedWithPhoto("old.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(id, Payload((decimal)kilometers, devices, "old.png")), CancellationToken.None));

        Assert.Equal(1m, (await Single(id)).KilometersOfMesh);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Apply_for_an_unknown_country_gives_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _applier.ApplyAsync(Request(999, Payload(12.5m, 3, null)), CancellationToken.None));
    }

    // Decline cleanup

    [Fact]
    public async Task Cleanup_deletes_the_new_photo_of_the_request()
    {
        int id = SeedWithPhoto("old.png");
        _files.Seed("new.png");

        await _applier.CleanupAsync(
            Request(id, Payload(12.5m, 3, "new.png", "mine.png", "image/png")), CancellationToken.None);

        Assert.False(_files.Exists("new.png"));
        Assert.True(_files.Exists("old.png"));
    }

    [Fact]
    public async Task Cleanup_never_deletes_a_photo_that_a_published_country_uses()
    {
        int id = SeedWithPhoto("old.png");

        // The request was approved halfway: the country already shows new.png.
        _countries.Seed("NO", 2m, 2, "new.png", OldInfo);
        _files.Seed("new.png");

        await _applier.CleanupAsync(
            Request(id, Payload(12.5m, 3, "new.png", "mine.png", "image/png")), CancellationToken.None);

        Assert.True(_files.Exists("new.png"));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_when_the_photo_was_kept_deletes_nothing()
    {
        int id = SeedWithPhoto("old.png");

        // The kept photo is the published one. It has no upload fields, so it is not a "new upload".
        await _applier.CleanupAsync(Request(id, Payload(12.5m, 3, "old.png")), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
        Assert.True(_files.Exists("old.png"));
    }

    [Fact]
    public async Task Cleanup_when_the_photo_was_removed_deletes_nothing()
    {
        int id = SeedWithPhoto("old.png");

        await _applier.CleanupAsync(Request(id, Payload(12.5m, 3, null)), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ this is not json")]
    public async Task Cleanup_with_a_broken_payload_does_not_throw_and_deletes_nothing(string? broken)
    {
        await _applier.CleanupAsync(Request(1, broken), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    // Already applied

    [Fact]
    public async Task Is_applied_when_the_published_country_already_shows_the_proposal()
    {
        int id = _countries.Seed("DK", 12.5m, 3, "new.png", NewInfo).Id;

        Assert.True(await _applier.IsAlreadyAppliedAsync(
            Request(id, Payload(12.5m, 3, "new.png", "mine.png", "image/png")), CancellationToken.None));
    }

    [Theory]
    [InlineData(2, 3, "new.png")]    // other km
    [InlineData(12.5, 4, "new.png")] // other devices
    [InlineData(12.5, 3, "other.png")] // other photo
    [InlineData(12.5, 3, null)]      // photo removed in the proposal
    public async Task Is_not_applied_when_the_published_country_differs(double kilometers, int devices, string? photo)
    {
        int id = _countries.Seed("DK", 12.5m, 3, "new.png", NewInfo).Id;

        Assert.False(await _applier.IsAlreadyAppliedAsync(
            Request(id, Payload((decimal)kilometers, devices, photo, NewInfo)), CancellationToken.None));
    }

    [Fact]
    public async Task Is_not_applied_when_only_the_info_text_differs()
    {
        int id = _countries.Seed("DK", 12.5m, 3, "new.png", OldInfo).Id;

        Assert.False(await _applier.IsAlreadyAppliedAsync(
            Request(id, Payload(12.5m, 3, "new.png")), CancellationToken.None));
    }

    [Fact]
    public async Task A_broken_payload_or_a_missing_target_is_not_applied()
    {
        Assert.False(await _applier.IsAlreadyAppliedAsync(Request(1, "{ not json"), CancellationToken.None));

        ChangeRequest noTarget = Request(1, Payload(12.5m, 3, null));
        noTarget.TargetId = null;
        Assert.False(await _applier.IsAlreadyAppliedAsync(noTarget, CancellationToken.None));
    }

    // Admin preview

    [Fact]
    public void Lists_the_new_photo_of_the_request()
    {
        IReadOnlyList<RequestFile> files = _applier.GetFiles(
            Request(1, Payload(12.5m, 3, "new.png", "mine.png", "image/png")));

        Assert.Equal([new RequestFile("new.png", "mine.png", "image/png")], files);
    }

    [Fact]
    public void Lists_nothing_when_the_photo_is_kept_removed_or_the_payload_is_broken()
    {
        Assert.Empty(_applier.GetFiles(Request(1, Payload(12.5m, 3, "old.png"))));
        Assert.Empty(_applier.GetFiles(Request(1, Payload(12.5m, 3, null))));
        Assert.Empty(_applier.GetFiles(Request(1, "{ not json")));
    }

    // Helpers

    // A country with 1 km, 1 device and the given photo, on the "server" too.
    private int SeedWithPhoto(string storedFileName)
    {
        _files.Seed(storedFileName);
        return _countries.Seed("DK", 1m, 1, storedFileName, OldInfo).Id;
    }

    private async Task<CountryDeployment> Single(int id) => await _countries.GetSingleAsync(id);

    private static ChangeRequest Request(int targetId, string? payloadJson, ChangeType type = ChangeType.Update) => new()
    {
        Id = 42,
        TargetType = ChangeTarget.CountryDeployment,
        Type = type,
        TargetId = targetId,
        PayloadJson = payloadJson,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = RequestTime
    };

    // Written with the same JSON settings the submitter uses.
    private static string Payload(
        decimal kilometers, int devices, string? photo,
        string? originalName = null, string? contentType = null) => Payload(kilometers, devices, photo, NewInfo, originalName, contentType);

    private static string Payload(
        decimal kilometers, int devices, string? photo, LocalizedText info,
        string? originalName = null, string? contentType = null) => JsonSerializer.Serialize(
        new CountryDeploymentSubmission
        {
            KilometersOfMesh = kilometers,
            NumberOfDevices = devices,
            Info = info,
            PhotoStoredFileName = photo,
            PhotoOriginalFileName = originalName,
            PhotoContentType = contentType
        },
        ChangeRequestJson.Options);
}