using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// Arrange, Act, Assert. The real service, validator and submitter get fake repositories.
public class MediaSubmissionServiceTests
{
    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();

    private static IOptions<MediaUploadOptions> UploadOptions() => Options.Create(new MediaUploadOptions
    {
        Rules = new Dictionary<MediaType, MediaFileRule>
        {
            [MediaType.Image] = new() { AllowedExtensions = [".jpg", ".png"], MaxBytes = 1_000_000 },
            [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 5_000_000 }
        }
    });

    // DI by hand.
    private static MediaSubmissionService Service(IFileRepository files, IChangeRequestRepository requests) =>
        new(new FakeTechnologyRepository(),
            files,
            new MediaFileValidator(UploadOptions()),
            new ChangeRequestSubmitter(requests, files, new FakeCurrentUser(), new OpenRequestGuard(requests)));

    private static AddMediaCommand Command(
        string fileName = "photo.png", long length = 3, string? contentType = "image/png") => new()
    {
        Content = new MemoryStream(new byte[] { 1, 2, 3 }),
        FileName = fileName,
        Length = length,
        ContentType = contentType,
        TechnologyTypes = ["Cultivation"],
        Title = new LocalizedText("Title", "Título", "Titre")
    };

    // Happy path

    [Fact]
    public async Task Submits_a_pending_create_request_with_the_stored_file()
    {
        ChangeRequest request = await Service(_files, _requests).SubmitAsync(Command(), CancellationToken.None);

        Assert.Equal(ChangeTarget.Media, request.TargetType);
        Assert.Equal(ChangeType.Create, request.Type);
        Assert.Null(request.TargetId);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Equal(7, request.RequestedBy);   // FakeCurrentUser
        Assert.Single(_requests.Requests);

        string stored = Assert.Single(_files.Saved);
        MediaSubmission payload = ChangeRequestPayload.Read<MediaSubmission>(request);
        Assert.Equal(stored, payload.StoredFileName);
        Assert.Equal("photo.png", payload.OriginalFileName);
        Assert.Equal("image/png", payload.ContentType);
        Assert.Equal(MediaType.Image, payload.MediaType);
        Assert.Equal(new LocalizedText("Title", "Título", "Titre"), payload.Title);
        Assert.Equal(["Cultivation"], payload.TechnologyTypes);
    }

    [Fact]
    public async Task The_media_type_follows_the_file_extension()
    {
        ChangeRequest request = await Service(_files, _requests)
            .SubmitAsync(Command("clip.mp4", contentType: "video/mp4"), CancellationToken.None);

        Assert.Equal(MediaType.Video, ChangeRequestPayload.Read<MediaSubmission>(request).MediaType);
    }

    [Fact]
    public async Task A_missing_content_type_becomes_the_general_type()
    {
        ChangeRequest request = await Service(_files, _requests)
            .SubmitAsync(Command(contentType: null), CancellationToken.None);

        Assert.Equal("application/octet-stream", ChangeRequestPayload.Read<MediaSubmission>(request).ContentType);
    }

    [Fact]
    public async Task Repeated_technologies_are_stored_once_and_an_empty_description_becomes_null()
    {
        AddMediaCommand command = Command();
        command.TechnologyTypes = ["Cultivation", "Cultivation", "Processing"];
        command.Description = new LocalizedText("", " ", "");

        ChangeRequest request = await Service(_files, _requests).SubmitAsync(command, CancellationToken.None);

        MediaSubmission payload = ChangeRequestPayload.Read<MediaSubmission>(request);
        Assert.Equal(["Cultivation", "Processing"], payload.TechnologyTypes);
        Assert.Null(payload.Description);
    }

    // Rules: when one is broken nothing is saved

    [Theory]
    [InlineData("notes.txt", 3)]       // extension not allowed
    [InlineData("photo.png", 0)]       // empty file
    [InlineData("photo.png", 2_000_000)] // larger than the image limit
    public async Task A_bad_file_is_refused_and_nothing_is_stored(string fileName, long length)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(Command(fileName, length), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Every_broken_rule_is_reported_at_once()
    {
        AddMediaCommand command = Command("notes.txt");
        command.Title = null;
        command.TechnologyTypes = ["Unicorn"];

        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(command, CancellationToken.None));

        Assert.Contains(error.Errors, message => message.Contains("Allowed types"));
        Assert.Contains(error.Errors, message => message.StartsWith("Title is required"));
        Assert.Contains(error.Errors, message => message.Contains("Unknown technology 'Unicorn'"));
        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task No_technology_is_refused()
    {
        AddMediaCommand command = Command();
        command.TechnologyTypes = [];

        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(command, CancellationToken.None));

        Assert.Contains(error.Errors, message => message.Contains("at least one technology"));
        Assert.Empty(_files.Saved);
    }

    // Failures after the rules passed

    [Fact]
    public async Task When_the_request_cannot_be_saved_the_stored_file_is_deleted()
    {
        FailingChangeRequestRepository failing = new();

        DataAccessException error = await Assert.ThrowsAsync<DataAccessException>(() =>
            Service(_files, failing).SubmitAsync(Command(), CancellationToken.None));

        Assert.Same(failing.Error, error);
        Assert.Equal(_files.Saved, _files.Deleted);   // no orphan file left on the data server
    }

    [Fact]
    public async Task When_the_file_cannot_be_stored_no_request_is_created()
    {
        FileRepositoryFailingOnSave brokenFiles = new(failOnCall: 1);

        await Assert.ThrowsAsync<DataAccessException>(() =>
            Service(brokenFiles, _requests).SubmitAsync(Command(), CancellationToken.None));

        Assert.Empty(_requests.Requests);
    }
}