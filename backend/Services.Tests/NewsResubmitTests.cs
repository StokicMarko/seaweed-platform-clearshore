using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// The real service, guard and validator get fake repositories (DI hand).
public class NewsResubmitTests
{
    private static readonly LocalizedText Title = new("t en", "t es", "t fr");
    private static readonly LocalizedText Text = new("b en", "b es", "b fr");

    private readonly FakeMyRequestsRepository _mine = new();
    private readonly InMemoryNewsRepository _news = new();
    private readonly FakeFileRepository _files = new();

    // A returned request that lists a.png and b.png.
    private static ChangeRequest Request(ChangeStatus status = ChangeStatus.Returned) => new()
    {
        Id = 1,
        TargetType = ChangeTarget.News,
        Type = ChangeType.Update,
        Status = status,
        RequestedBy = 7,
        PayloadJson = JsonSerializer.Serialize(new NewsSubmission
        {
            Title = Title,
            Text = Text,
            Files = [new("a.png", "a.png", "image/png"), new("b.png", "b.png", "image/png")]
        }, ChangeRequestJson.Options)
    };

    private NewsResubmitService ServiceFor(ChangeRequest stored)
    {
        IOptions<MediaUploadOptions> options = Options.Create(new MediaUploadOptions
        {
            MaxFilesPerNews = 3,
            Rules = new Dictionary<MediaType, MediaFileRule>
            {
                [MediaType.Image] = new() { AllowedExtensions = [".png"], MaxBytes = 1_000_000 }
            }
        });

        MyRequestsService myRequests = new(
            _mine,
            new SingleRequestRepository(stored),
            new ChangeRequestApplierRegistry([new NewsChangeRequestApplier(_news, _files)]),
            _files,
            new FakeCurrentUser());

        return new NewsResubmitService(
            new ReturnedRequestGuard(myRequests), _mine, _news, _files, new MediaFileValidator(options), options);
    }

    private static UpdateNewsCommand Command(string[] kept, params string[] newFileNames) => new()
    {
        Title = Title,
        Text = Text,
        KeptFiles = [.. kept],
        NewFiles = newFileNames.Select(name => new NewsUploadFile
        {
            Content = new MemoryStream([1]),
            FileName = name,
            Length = 1,
            ContentType = "image/png"
        }).ToList()
    };

    private List<string> SavedFiles() =>
        JsonSerializer.Deserialize<NewsSubmission>(_mine.SavedPayload!, ChangeRequestJson.Options)!
            .Files.Select(file => file.StoredFileName).ToList();

    [Fact]
    public async Task Kept_and_new_files_are_saved_and_status_is_pending()
    {
        await ServiceFor(Request()).ResubmitAsync(1, Command(["a.png", "b.png"], "c.png"), default);

        Assert.Equal(ChangeStatus.Pending, _mine.SavedStatus);
        Assert.Equal(["a.png", "b.png", "stored-0.png"], SavedFiles());
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task A_dropped_file_is_deleted_but_a_published_one_stays()
    {
        _news.Seed(Title, Text, DateTimeOffset.UtcNow, "a.png");

        await ServiceFor(Request()).ResubmitAsync(1, Command([]), default);

        Assert.Empty(SavedFiles());
        Assert.Equal(["b.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task If_saving_fails_only_the_new_file_is_deleted()
    {
        _mine.FailOnUpdate = true;

        await Assert.ThrowsAsync<DataAccessException>(
            () => ServiceFor(Request()).ResubmitAsync(1, Command([], "c.png"), default));

        Assert.Equal(["stored-0.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Keeping_a_file_of_another_request_is_refused()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request()).ResubmitAsync(1, Command(["other.png"], "c.png"), default));

        Assert.Empty(_files.Saved);
        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task Too_many_files_are_refused()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request()).ResubmitAsync(1, Command(["a.png", "b.png"], "c.png", "d.png"), default));

        Assert.Empty(_files.Saved);
        Assert.Null(_mine.SavedPayload);
    }

    [Fact]
    public async Task A_pending_request_cannot_be_resubmitted()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(
            () => ServiceFor(Request(ChangeStatus.Pending)).ResubmitAsync(1, Command([]), default));

        Assert.Null(_mine.SavedPayload);
    }
}