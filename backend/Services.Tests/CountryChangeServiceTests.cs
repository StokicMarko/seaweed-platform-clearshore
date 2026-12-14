using System.Text;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

public class CountryChangeServiceTests
{
    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();
    private readonly InMemoryCountryRepository _countries = new();
    private readonly CountryChangeService _service;

    public CountryChangeServiceTests()
    {
        MediaUploadOptions options = new()
        {
            Rules =
            {
                [MediaType.Image] = new MediaFileRule { AllowedExtensions = [".png", ".jpg"], MaxBytes = 1_000_000 },
                [MediaType.Video] = new MediaFileRule { AllowedExtensions = [".mp4"], MaxBytes = 1_000_000 }
            }
        };

        _service = new CountryChangeService(
            _countries,
            _files,
            new MediaFileValidator(Options.Create(options)),
            new OpenRequestGuard(_requests),
            new ChangeRequestSubmitter(_requests, _files, new FakeCurrentUser(), new OpenRequestGuard(_requests)));
    }

    // A country with a current photo, so "keep" has something to keep.
    private int SeedCountry() => _countries.Seed("DK", 1m, 1, "current.png", new LocalizedText("a", "b", "c")).Id;

    private static UpdateCountryCommand ValidCommand() => new()
    {
        KilometersOfMesh = 10m,
        NumberOfDevices = 4,
        Info = new LocalizedText("en", "es", "fr")
    };

    private static void WithPhoto(UpdateCountryCommand command, string fileName)
    {
        command.Content = new MemoryStream(Encoding.UTF8.GetBytes("x"));
        command.FileName = fileName;
        command.Length = 1;
        command.ContentType = "image/png";
    }

    private static CountryDeploymentSubmission PayloadOf(ChangeRequest request) =>
        ChangeRequestPayload.Read<CountryDeploymentSubmission>(request);

    [Fact]
    public async Task Without_a_file_and_without_keep_the_photo_is_removed()
    {
        int id = SeedCountry();

        ChangeRequest request = await _service.SubmitUpdateAsync(id, ValidCommand(), default);

        Assert.Equal(ChangeTarget.CountryDeployment, request.TargetType);
        Assert.Equal(ChangeType.Update, request.Type);
        Assert.Equal(id, request.TargetId);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        CountryDeploymentSubmission payload = PayloadOf(request);
        Assert.Null(payload.PhotoStoredFileName);
        Assert.Null(payload.PhotoOriginalFileName);
        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Keep_puts_the_current_stored_name_into_the_payload_and_stores_nothing()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        command.KeepPhoto = true;

        ChangeRequest request = await _service.SubmitUpdateAsync(id, command, default);

        CountryDeploymentSubmission payload = PayloadOf(request);
        Assert.Equal("current.png", payload.PhotoStoredFileName);
        Assert.Null(payload.PhotoOriginalFileName);
        Assert.Null(payload.PhotoContentType);
        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Keep_on_a_country_without_a_photo_gives_no_photo()
    {
        int id = _countries.Seed("NO", 0m, 0, null, new LocalizedText("", "", "")).Id;
        UpdateCountryCommand command = ValidCommand();
        command.KeepPhoto = true;

        ChangeRequest request = await _service.SubmitUpdateAsync(id, command, default);

        Assert.Null(PayloadOf(request).PhotoStoredFileName);
    }

    [Fact]
    public async Task A_new_file_is_stored_and_wins_over_keep()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        command.KeepPhoto = true;
        WithPhoto(command, "mine.png");

        ChangeRequest request = await _service.SubmitUpdateAsync(id, command, default);

        string stored = Assert.Single(_files.Saved);
        CountryDeploymentSubmission payload = PayloadOf(request);
        Assert.Equal(stored, payload.PhotoStoredFileName);
        Assert.Equal("mine.png", payload.PhotoOriginalFileName);
        Assert.Equal("image/png", payload.PhotoContentType);
    }

    [Fact]
    public async Task The_country_itself_is_not_changed_by_a_submit()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        WithPhoto(command, "mine.png");

        await _service.SubmitUpdateAsync(id, command, default);

        CountryDeployment country = await _countries.GetSingleAsync(id);
        Assert.Equal(1m, country.KilometersOfMesh);
        Assert.Equal("current.png", country.PhotoStoredFileName);
    }

    [Fact]
    public async Task A_file_that_is_not_an_image_is_refused_and_nothing_is_stored()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        WithPhoto(command, "clip.mp4");

        await Assert.ThrowsAsync<ValidationFailedException>(() => _service.SubmitUpdateAsync(id, command, default));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Broken_values_are_refused_before_the_photo_is_stored()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        command.KilometersOfMesh = -1m;
        WithPhoto(command, "mine.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() => _service.SubmitUpdateAsync(id, command, default));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Info_text_in_only_some_languages_is_refused()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        command.Info = new LocalizedText("only english", "", "");

        await Assert.ThrowsAsync<ValidationFailedException>(() => _service.SubmitUpdateAsync(id, command, default));

        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task No_info_text_at_all_is_allowed()
    {
        int id = SeedCountry();
        UpdateCountryCommand command = ValidCommand();
        command.Info = new LocalizedText("", "", "");

        ChangeRequest request = await _service.SubmitUpdateAsync(id, command, default);

        Assert.Equal(ChangeStatus.Pending, request.Status);
    }

    [Theory]
    [InlineData(ChangeStatus.Pending)]
    [InlineData(ChangeStatus.Returned)]
    public async Task An_open_request_blocks_the_edit_and_stores_nothing(ChangeStatus status)
    {
        int id = SeedCountry();
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1, TargetType = ChangeTarget.CountryDeployment, TargetId = id, Type = ChangeType.Update, Status = status
        });
        UpdateCountryCommand command = ValidCommand();
        WithPhoto(command, "mine.png");

        await Assert.ThrowsAsync<OpenRequestExistsException>(() => _service.SubmitUpdateAsync(id, command, default));
        await Assert.ThrowsAsync<OpenRequestExistsException>(() => _service.EnsureCanChangeAsync(id));

        Assert.Empty(_files.Saved);
        Assert.Single(_requests.Requests); // only the one that was already there
    }

    [Fact]
    public async Task An_unknown_country_gives_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SubmitUpdateAsync(999, ValidCommand(), default));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.EnsureCanChangeAsync(999));
    }

    [Fact]
    public async Task Open_requests_lists_only_the_country_ones()
    {
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1, TargetType = ChangeTarget.CountryDeployment, TargetId = 3, Type = ChangeType.Update, Status = ChangeStatus.Pending
        });
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 2, TargetType = ChangeTarget.Media, TargetId = 5, Type = ChangeType.Update, Status = ChangeStatus.Pending
        });

        List<ChangeRequest> open = await _service.GetOpenRequestsAsync();

        Assert.Equal(3, Assert.Single(open).TargetId);
    }
}