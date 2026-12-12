using ApiContracts.News;
using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

public class NewsSubmissionServiceTests
{
    private const long OneMb = 1024 * 1024;

    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();

    // Same shape as appsettings.json.
    private static IOptions<MediaUploadOptions> UploadOptions(int maxFiles) => Options.Create(new MediaUploadOptions
    {
        MaxFilesPerNews = maxFiles,
        Rules = new Dictionary<MediaType, MediaFileRule>
        {
            [MediaType.Image] = new() { AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"], MaxBytes = 10 * OneMb },
            [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 200 * OneMb },
            [MediaType.Model3D] = new() { AllowedExtensions = [".glb"], MaxBytes = 50 * OneMb }
        }
    });

    // DI by hand: the real service, validator and submitter get fake repositories.
    private static NewsSubmissionService Service(
        IFileRepository files, IChangeRequestRepository requests, int maxFiles = 3)
    {
        IOptions<MediaUploadOptions> options = UploadOptions(maxFiles);
        return new NewsSubmissionService(
            files,
            new MediaFileValidator(options),
            new ChangeRequestSubmitter(requests, files, new FakeCurrentUser(), new OpenRequestGuard(requests)),
            options);
    }

    private static AddNewsCommand Command(params string[] fileNames) => new()
    {
        Title = new LocalizedText("t en", "t es", "t fr"),
        Text = new LocalizedText("b en", "b es", "b fr"),
        Files = fileNames.Select(name => new NewsUploadFile
        {
            Content = new MemoryStream(new byte[] { 1, 2, 3 }),
            FileName = name,
            Length = 3,
            ContentType = "image/png"
        }).ToList()
    };

    [Fact]
    public async Task Submits_a_pending_news_request_with_no_files()
    {
        ChangeRequest request = await Service(_files, _requests).SubmitAsync(Command(), CancellationToken.None);

        Assert.Equal(ChangeTarget.News, request.TargetType);
        Assert.Equal(ChangeType.Create, request.Type);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Null(request.TargetId);
        Assert.Empty(_files.Saved);
        Assert.Empty(ChangeRequestPayload.Read<NewsSubmission>(request).Files);
    }

    [Fact]
    public async Task Stores_every_file_and_lists_them_in_the_payload()
    {
        ChangeRequest request = await Service(_files, _requests)
            .SubmitAsync(Command("a.png", "b.jpg"), CancellationToken.None);

        Assert.Equal(["stored-0.png", "stored-1.jpg"], _files.Saved);
        NewsSubmission payload = ChangeRequestPayload.Read<NewsSubmission>(request);
        Assert.Equal(
            [new MediaFile("stored-0.png", "a.png", "image/png"), new MediaFile("stored-1.jpg", "b.jpg", "image/png")],
            payload.Files);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task The_payload_matches_the_shared_news_payload_dto()
    {
        ChangeRequest request = await Service(_files, _requests)
            .SubmitAsync(Command("a.png"), CancellationToken.None);

        NewsPayloadDto dto = JsonSerializer.Deserialize<NewsPayloadDto>(request.PayloadJson!, ChangeRequestJson.Options)!;

        Assert.Equal("t es", dto.Title.Es);
        Assert.Equal("b fr", dto.Text.Fr);
        NewsPayloadFileDto file = Assert.Single(dto.Files);
        Assert.Equal("stored-0.png", file.StoredFileName);
        Assert.Equal("a.png", file.OriginalFileName);
    }

    [Fact]
    public async Task Refuses_a_missing_title_or_text_and_saves_nothing()
    {
        AddNewsCommand command = Command("a.png");
        command.Title = new LocalizedText("", "", "");
        command.Text = null;

        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(command, CancellationToken.None));

        Assert.Equal(2, error.Errors.Count);
        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Refuses_a_3d_model_and_saves_nothing()
    {
        ValidationFailedException error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(Command("a.png", "boom.glb"), CancellationToken.None));

        Assert.Contains(error.Errors, message => message.Contains("3D model"));
        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Refuses_an_unsupported_file_and_saves_nothing()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests).SubmitAsync(Command("a.png", "virus.exe"), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Refuses_more_files_than_the_limit()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Service(_files, _requests, maxFiles: 2)
                .SubmitAsync(Command("a.png", "b.png", "c.png"), CancellationToken.None));

        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Deletes_the_files_already_saved_when_a_later_save_fails()
    {
        FileRepositoryFailingOnSave files = new(failOnCall: 2);

        await Assert.ThrowsAsync<DataAccessException>(() =>
            Service(files, _requests).SubmitAsync(Command("a.png", "b.png", "c.png"), CancellationToken.None));

        Assert.Equal(["stored-0.png"], files.Saved);
        Assert.Equal(["stored-0.png"], files.Deleted);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Deletes_all_saved_files_when_the_request_cannot_be_saved()
    {
        FailingChangeRequestRepository failing = new();

        DataAccessException error = await Assert.ThrowsAsync<DataAccessException>(() =>
            Service(_files, failing).SubmitAsync(Command("a.png", "b.png"), CancellationToken.None));

        Assert.Same(failing.Error, error);
        Assert.Equal(_files.Saved, _files.Deleted);
        Assert.Equal(2, _files.Deleted.Count);
    }
}