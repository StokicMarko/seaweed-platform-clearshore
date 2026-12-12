using System.Text.Json;
using Entities;
using Microsoft.Extensions.Options;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// The real service, validator, guard and submitter get fake repositories (DI by hand).
public class NewsChangeServiceTests
{
    private const long OneMb = 1024 * 1024;
    private static readonly DateTimeOffset Published = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly LocalizedText Title = new("t en", "t es", "t fr");
    private static readonly LocalizedText Text = new("b en", "b es", "b fr");

    private readonly InMemoryNewsRepository _news = new();
    private readonly FakeChangeRequestRepository _requests = new();
    private readonly FakeFileRepository _files = new();

    private NewsChangeService CreateService(int maxFiles = 3, IChangeRequestRepository? requestsToSave = null)
    {
        IOptions<MediaUploadOptions> options = Options.Create(new MediaUploadOptions
        {
            MaxFilesPerNews = maxFiles,
            Rules = new Dictionary<MediaType, MediaFileRule>
            {
                [MediaType.Image] = new() { AllowedExtensions = [".jpg", ".png"], MaxBytes = 10 * OneMb }
            }
        });

        return new NewsChangeService(
            _news,
            _files,
            new MediaFileValidator(options),
            new OpenRequestGuard(_requests),
            new ChangeRequestSubmitter(requestsToSave ?? _requests, _files, new FakeCurrentUser(), new OpenRequestGuard(requestsToSave ?? _requests)),
            options);
    }

    private static UpdateNewsCommand Command(string[] kept, params string[] newFileNames) => new()
    {
        Title = Title,
        Text = Text,
        KeptFiles = [.. kept],
        NewFiles = newFileNames.Select(name => new NewsUploadFile
        {
            Content = new MemoryStream(new byte[] { 1, 2, 3 }),
            FileName = name,
            Length = 3,
            ContentType = "image/png"
        }).ToList()
    };

    private void AddOpen(int newsId, ChangeStatus status) =>
        _requests.Requests.Add(new ChangeRequest
        {
            Id = 1, TargetType = ChangeTarget.News, TargetId = newsId, Type = ChangeType.Update, Status = status
        });

    private static List<string> PayloadFiles(ChangeRequest request) =>
        ChangeRequestPayload.Read<NewsSubmission>(request).Files.Select(file => file.StoredFileName).ToList();

    // Edit: kept + new files

    [Fact]
    public async Task Update_keeping_a_and_b_and_adding_c_sends_all_three()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png", "b.png");

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command(["a.png", "b.png"], "c.png"), CancellationToken.None);

        Assert.Equal(ChangeTarget.News, request.TargetType);
        Assert.Equal(ChangeType.Update, request.Type);
        Assert.Equal(item.Id, request.TargetId);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Equal(["a.png", "b.png", "stored-0.png"], PayloadFiles(request));
        Assert.Equal(["stored-0.png"], _files.Saved);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Kept_files_keep_their_original_name_and_type()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png");

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command(["a.png"]), CancellationToken.None);

        MediaFile kept = Assert.Single(ChangeRequestPayload.Read<NewsSubmission>(request).Files);
        Assert.Equal(new MediaFile("a.png", "original-a.png", "image/png"), kept);
    }

    [Fact]
    public async Task Leaving_a_file_out_removes_it_from_the_payload_but_deletes_nothing_yet()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png", "b.png");

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command(["a.png"]), CancellationToken.None);

        Assert.Equal(["a.png"], PayloadFiles(request));
        Assert.Empty(_files.DeleteAttempts);
        Assert.Equal(2, _news.Items.Single().Files.Count); // the published item is unchanged
    }

    [Fact]
    public async Task Update_with_no_files_before_and_after_gives_an_empty_list()
    {
        NewsItem item = _news.Seed(Title, Text, Published);

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command([]), CancellationToken.None);

        Assert.Empty(PayloadFiles(request));
        Assert.Empty(_files.Saved);
    }

    [Fact]
    public async Task Removing_every_file_gives_an_empty_list()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png", "b.png");

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command([]), CancellationToken.None);

        Assert.Empty(PayloadFiles(request));
    }

    [Fact]
    public async Task Update_with_several_new_files_saves_them_all()
    {
        NewsItem item = _news.Seed(Title, Text, Published);

        ChangeRequest request = await CreateService().SubmitUpdateAsync(
            item.Id, Command([], "a.png", "b.png", "c.png"), CancellationToken.None);

        Assert.Equal(["stored-0.png", "stored-1.png", "stored-2.png"], PayloadFiles(request));
        Assert.Equal(3, _files.Saved.Count);
    }

    // Edit: rules (ALT1, ALT2)

    [Fact]
    public async Task Too_many_files_in_total_is_refused_and_stores_nothing()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png", "b.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() => CreateService(maxFiles: 3).SubmitUpdateAsync(
            item.Id, Command(["a.png", "b.png"], "c.png", "d.png"), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task Keeping_a_file_that_is_not_part_of_the_item_is_refused()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() => CreateService().SubmitUpdateAsync(
            item.Id, Command(["someone-elses.png"]), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task A_missing_title_is_refused_and_stores_nothing()
    {
        NewsItem item = _news.Seed(Title, Text, Published);
        UpdateNewsCommand command = Command([], "c.png");
        command.Title = null;

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            CreateService().SubmitUpdateAsync(item.Id, command, CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task An_unsupported_file_type_is_refused_and_stores_nothing()
    {
        NewsItem item = _news.Seed(Title, Text, Published);

        await Assert.ThrowsAsync<ValidationFailedException>(() => CreateService().SubmitUpdateAsync(
            item.Id, Command([], "virus.exe"), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Empty(_requests.Requests);
    }

    [Fact]
    public async Task When_the_request_cannot_be_saved_the_new_file_is_deleted_but_the_kept_file_is_not()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png");
        FailingChangeRequestRepository failing = new();

        DataAccessException error = await Assert.ThrowsAsync<DataAccessException>(() =>
            CreateService(requestsToSave: failing).SubmitUpdateAsync(
                item.Id, Command(["a.png"], "c.png"), CancellationToken.None));

        Assert.Same(failing.Error, error);
        Assert.Equal(["stored-0.png"], _files.DeleteAttempts); // never a.png: it is published
    }

    // Open request (409) and unknown item (404)

    [Theory]
    [InlineData(ChangeStatus.Pending)]
    [InlineData(ChangeStatus.Returned)]
    public async Task Update_is_blocked_by_an_open_request_and_stores_nothing(ChangeStatus status)
    {
        NewsItem item = _news.Seed(Title, Text, Published);
        AddOpen(item.Id, status);

        await Assert.ThrowsAsync<OpenRequestExistsException>(() =>
            CreateService().SubmitUpdateAsync(item.Id, Command([], "c.png"), CancellationToken.None));

        Assert.Empty(_files.Saved);
        Assert.Single(_requests.Requests); // only the one that was already there
    }

    [Theory]
    [InlineData(ChangeStatus.Pending)]
    [InlineData(ChangeStatus.Returned)]
    public async Task Delete_is_blocked_by_an_open_request(ChangeStatus status)
    {
        NewsItem item = _news.Seed(Title, Text, Published);
        AddOpen(item.Id, status);

        await Assert.ThrowsAsync<OpenRequestExistsException>(() => CreateService().SubmitDeleteAsync(item.Id));

        Assert.Single(_requests.Requests);
    }

    [Fact]
    public async Task An_open_request_on_another_news_item_does_not_block()
    {
        NewsItem item = _news.Seed(Title, Text, Published);
        AddOpen(item.Id + 1, ChangeStatus.Pending);

        await CreateService().EnsureCanChangeAsync(item.Id);
    }

    [Fact]
    public async Task Availability_check_is_refused_when_a_request_is_open()
    {
        NewsItem item = _news.Seed(Title, Text, Published);
        AddOpen(item.Id, ChangeStatus.Pending);

        await Assert.ThrowsAsync<OpenRequestExistsException>(() => CreateService().EnsureCanChangeAsync(item.Id));
    }

    [Fact]
    public async Task An_unknown_item_gives_not_found()
    {
        NewsChangeService service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(() => service.EnsureCanChangeAsync(99));
        await Assert.ThrowsAsync<NotFoundException>(() => service.SubmitDeleteAsync(99));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.SubmitUpdateAsync(99, Command([]), CancellationToken.None));
    }

    // Delete

    [Fact]
    public async Task Delete_creates_a_pending_request_without_payload_and_changes_nothing()
    {
        NewsItem item = _news.Seed(Title, Text, Published, "a.png", "b.png");

        ChangeRequest request = await CreateService().SubmitDeleteAsync(item.Id);

        Assert.Equal(ChangeType.Delete, request.Type);
        Assert.Equal(item.Id, request.TargetId);
        Assert.Equal(ChangeStatus.Pending, request.Status);
        Assert.Null(request.PayloadJson);
        Assert.Single(_news.Items);
        Assert.Empty(_files.DeleteAttempts);
    }

    // Open requests list

    [Fact]
    public async Task Open_requests_are_only_the_news_items_with_a_pending_or_returned_request()
    {
        _requests.Requests.Add(new ChangeRequest { Id = 1, TargetType = ChangeTarget.News, TargetId = 5, Type = ChangeType.Update, Status = ChangeStatus.Pending });
        _requests.Requests.Add(new ChangeRequest { Id = 2, TargetType = ChangeTarget.News, TargetId = 6, Type = ChangeType.Delete, Status = ChangeStatus.Returned });
        _requests.Requests.Add(new ChangeRequest { Id = 3, TargetType = ChangeTarget.News, TargetId = null, Type = ChangeType.Create, Status = ChangeStatus.Pending });
        _requests.Requests.Add(new ChangeRequest { Id = 4, TargetType = ChangeTarget.Media, TargetId = 7, Type = ChangeType.Update, Status = ChangeStatus.Pending });

        List<ChangeRequest> open = await CreateService().GetOpenRequestsAsync();

        Assert.Equal([5, 6], open.Select(request => request.TargetId));
    }
}