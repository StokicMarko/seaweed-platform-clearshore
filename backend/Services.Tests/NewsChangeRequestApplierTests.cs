using System.Text.Json;
using Entities;
using RepositoryContracts;
using Xunit;

namespace Services.Tests;

// The tests talk to the applier only through IChangeRequestApplier and use fakes for the repositories (D in SOLID).
public class NewsChangeRequestApplierTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly LocalizedText Title = new("t en", "t es", "t fr");
    private static readonly LocalizedText Text = new("b en", "b es", "b fr");

    private readonly InMemoryNewsRepository _news = new();
    private readonly InMemoryFileRepository _files = new();
    private readonly IChangeRequestApplier _applier;

    public NewsChangeRequestApplierTests()
    {
        _applier = new NewsChangeRequestApplier(_news, _files);
    }

    // Apply: create

    [Fact]
    public async Task Create_with_no_files_publishes_the_item_and_sends_the_request_id()
    {
        await _applier.ApplyAsync(Request(42, Payload()), CancellationToken.None);

        NewsItem created = Assert.Single(_news.Items);
        Assert.Equal(Title, created.Title);
        Assert.Equal(Text, created.Text);
        Assert.Empty(created.Files);
        Assert.Equal([42], _news.CreateCalls);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Create_with_several_files_publishes_all_of_them()
    {
        await _applier.ApplyAsync(Request(42, Payload("a.png", "b.png", "c.png")), CancellationToken.None);

        NewsItem created = Assert.Single(_news.Items);
        Assert.Equal(["a.png", "b.png", "c.png"], created.Files.Select(file => file.StoredFileName));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Create_twice_gives_one_item()
    {
        ChangeRequest request = Request(42, Payload("a.png"));

        await _applier.ApplyAsync(request, CancellationToken.None);
        await _applier.ApplyAsync(request, CancellationToken.None);

        Assert.Single(_news.Items);
        Assert.Equal([42, 42], _news.CreateCalls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task Apply_with_a_broken_payload_is_refused_and_creates_nothing(string? broken)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, broken), CancellationToken.None));

        Assert.Empty(_news.Items);
    }

    [Fact]
    public async Task Apply_without_a_text_is_refused_and_creates_nothing()
    {
        string noText = JsonSerializer.Serialize(
            new NewsSubmission { Title = Title, Text = new LocalizedText("", "", "") },
            ChangeRequestJson.Options);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, noText), CancellationToken.None));

        Assert.Empty(_news.Items);
    }

    // Apply: update

    [Fact]
    public async Task Update_keeping_two_files_and_adding_one_publishes_all_three_and_deletes_nothing()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png", "c.png");

        await Apply(UpdateRequest(item.Id, Payload("a.png", "b.png", "c.png")));

        Assert.Equal(Title, item.Title);
        Assert.Equal(Text, item.Text);
        Assert.Equal(["a.png", "b.png", "c.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_that_leaves_a_file_out_deletes_only_that_file()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png");

        await Apply(UpdateRequest(item.Id, Payload("a.png")));

        Assert.Equal(["a.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Equal(["b.png"], _files.DeleteAttempts);
        Assert.True(_files.Exists("a.png"));
        Assert.False(_files.Exists("b.png"));
    }

    [Fact]
    public async Task Update_replacing_every_file_deletes_all_the_old_ones()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png", "c.png", "d.png");

        await Apply(UpdateRequest(item.Id, Payload("c.png", "d.png")));

        Assert.Equal(["c.png", "d.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Equal(["a.png", "b.png"], _files.DeleteAttempts);
        Assert.True(_files.Exists("c.png"));
        Assert.True(_files.Exists("d.png"));
    }

    [Fact]
    public async Task Update_that_removes_every_file_deletes_them_all()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png");

        await Apply(UpdateRequest(item.Id, Payload()));

        Assert.Empty(item.Files);
        Assert.Equal(["a.png", "b.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_of_an_item_without_files_changes_the_text_only()
    {
        NewsItem item = SeedOld();

        await Apply(UpdateRequest(item.Id, Payload()));

        Assert.Equal(Title, item.Title);
        Assert.Empty(item.Files);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_twice_deletes_the_dropped_file_only_once()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png");
        ChangeRequest request = UpdateRequest(item.Id, Payload("a.png"));

        await Apply(request);
        await Apply(request);

        Assert.Equal(["a.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Equal(["b.png"], _files.DeleteAttempts);
        Assert.True(_files.Exists("a.png"));
    }

    [Fact]
    public async Task Update_still_succeeds_when_the_dropped_file_cannot_be_deleted()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png");
        _files.FailOnDelete = true;

        await Apply(UpdateRequest(item.Id, Payload("a.png")));

        Assert.Equal(["a.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Equal(["b.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_of_an_unknown_item_gives_not_found_and_deletes_nothing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Apply(UpdateRequest(999, Payload("a.png"))));

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_without_a_target_id_is_refused()
    {
        SeedOld("a.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Apply(Request(42, Payload("a.png"), ChangeType.Update, targetId: null)));

        Assert.Empty(_files.DeleteAttempts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public async Task Update_with_a_broken_payload_is_refused_and_changes_nothing(string? broken)
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");

        await Assert.ThrowsAsync<ValidationFailedException>(() => Apply(UpdateRequest(item.Id, broken)));

        Assert.Equal(new LocalizedText("old en", "old es", "old fr"), item.Title);
        Assert.Equal(["a.png"], item.Files.Select(file => file.StoredFileName));
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_without_a_title_is_refused_and_deletes_nothing()
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");
        string noTitle = JsonSerializer.Serialize(
            new NewsSubmission { Title = new LocalizedText("", "", ""), Text = Text },
            ChangeRequestJson.Options);

        await Assert.ThrowsAsync<ValidationFailedException>(() => Apply(UpdateRequest(item.Id, noTitle)));

        Assert.Single(item.Files);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Update_with_a_missing_files_list_is_refused_so_it_cannot_remove_every_file()
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");
        string filesNull = JsonSerializer.Serialize(
            new { Title, Text, Files = (List<MediaFile>?)null }, ChangeRequestJson.Options);

        await Assert.ThrowsAsync<ValidationFailedException>(() => Apply(UpdateRequest(item.Id, filesNull)));

        Assert.Single(item.Files);
        Assert.Empty(_files.DeleteAttempts);
    }

    // Apply: delete

    [Fact]
    public async Task Delete_removes_the_item_and_all_its_files()
    {
        NewsItem item = SeedOld("a.png", "b.png", "c.png");
        SeedFiles("a.png", "b.png", "c.png");

        await Apply(DeleteRequest(item.Id));

        Assert.Empty(_news.Items);
        Assert.Equal(["a.png", "b.png", "c.png"], _files.DeleteAttempts);
        Assert.False(_files.Exists("a.png"));
    }

    [Fact]
    public async Task Delete_of_an_item_without_files_removes_it_and_deletes_no_file()
    {
        NewsItem item = SeedOld();

        await Apply(DeleteRequest(item.Id));

        Assert.Empty(_news.Items);
        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Delete_twice_does_not_throw_and_deletes_the_files_once()
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");
        ChangeRequest request = DeleteRequest(item.Id);

        await Apply(request);
        await Apply(request);

        Assert.Empty(_news.Items);
        Assert.Equal(["a.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Delete_of_an_unknown_item_does_not_throw()
    {
        await Apply(DeleteRequest(999));

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Delete_still_succeeds_when_the_files_cannot_be_deleted()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        _files.FailOnDelete = true;

        await Apply(DeleteRequest(item.Id));

        Assert.Empty(_news.Items);
        Assert.Equal(["a.png", "b.png"], _files.DeleteAttempts); // one failed delete does not stop the next
    }

    [Fact]
    public async Task Delete_without_a_target_id_is_refused()
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() => Apply(DeleteRequest(null)));
    }

    // Decline cleanup

    [Fact]
    public async Task Cleanup_deletes_every_file_of_the_request()
    {
        _files.Seed("a.png");
        _files.Seed("b.png");

        await _applier.CleanupAsync(Request(42, Payload("a.png", "b.png")), CancellationToken.None);

        Assert.False(_files.Exists("a.png"));
        Assert.False(_files.Exists("b.png"));
    }

    [Fact]
    public async Task Cleanup_never_deletes_a_file_that_a_published_news_item_uses()
    {
        _files.Seed("a.png");
        _files.Seed("b.png");
        _news.Seed(Title, Text, RequestTime, "b.png");

        await _applier.CleanupAsync(Request(42, Payload("a.png", "b.png")), CancellationToken.None);

        Assert.False(_files.Exists("a.png"));
        Assert.True(_files.Exists("b.png"));
        Assert.Equal(["a.png"], _files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_of_a_request_without_files_deletes_nothing()
    {
        await _applier.CleanupAsync(Request(42, Payload()), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_does_not_fail_when_a_file_is_already_gone()
    {
        // "a.png" was never seeded, so the file server answers NotFound. The next file is still deleted.
        _files.Seed("b.png");

        await _applier.CleanupAsync(Request(42, Payload("a.png", "b.png")), CancellationToken.None);

        Assert.Equal(["a.png", "b.png"], _files.DeleteAttempts);
        Assert.False(_files.Exists("b.png"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ this is not json")]
    public async Task Cleanup_with_a_broken_payload_does_not_throw_and_deletes_nothing(string? broken)
    {
        await _applier.CleanupAsync(Request(42, broken), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_of_an_edit_deletes_only_the_new_files_never_the_published_ones()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png", "c.png");

        await _applier.CleanupAsync(UpdateRequest(item.Id, Payload("a.png", "b.png", "c.png")), CancellationToken.None);

        Assert.Equal(["c.png"], _files.DeleteAttempts);
        Assert.True(_files.Exists("a.png"));
        Assert.True(_files.Exists("b.png"));
    }

    [Fact]
    public async Task Cleanup_of_an_edit_without_new_files_deletes_nothing()
    {
        NewsItem item = SeedOld("a.png", "b.png");
        SeedFiles("a.png", "b.png");

        await _applier.CleanupAsync(UpdateRequest(item.Id, Payload("a.png")), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
    }

    [Fact]
    public async Task Cleanup_of_a_delete_request_deletes_nothing()
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");

        await _applier.CleanupAsync(DeleteRequest(item.Id), CancellationToken.None);

        Assert.Empty(_files.DeleteAttempts);
        Assert.True(_files.Exists("a.png"));
    }

    // Already applied

    [Fact]
    public async Task Is_applied_when_a_published_news_item_uses_one_of_the_files()
    {
        _news.Seed(Title, Text, RequestTime, "b.png");

        Assert.True(await _applier.IsAlreadyAppliedAsync(Request(42, Payload("a.png", "b.png")), CancellationToken.None));
    }

    [Fact]
    public async Task Is_not_applied_when_no_published_news_item_uses_the_files()
    {
        _news.Seed(Title, Text, RequestTime, "other.png");

        Assert.False(await _applier.IsAlreadyAppliedAsync(Request(42, Payload("a.png")), CancellationToken.None));
    }

    [Fact]
    public async Task A_request_without_files_is_never_applied_so_it_can_always_be_declined()
    {
        // Even with the same news already published: declining deletes no file, so it cannot hurt.
        _news.Seed(Title, Text, RequestTime.AddMinutes(5));

        Assert.False(await _applier.IsAlreadyAppliedAsync(Request(42, Payload()), CancellationToken.None));
    }

    [Fact]
    public async Task A_broken_payload_is_not_applied()
    {
        Assert.False(await _applier.IsAlreadyAppliedAsync(Request(42, "{ not json"), CancellationToken.None));
    }

    [Fact]
    public async Task An_edit_that_keeps_published_files_is_not_applied_before_approval_so_it_can_be_declined()
    {
        NewsItem item = SeedOld("a.png", "b.png");

        Assert.False(await _applier.IsAlreadyAppliedAsync(
            UpdateRequest(item.Id, Payload("a.png", "b.png", "c.png")), CancellationToken.None));
    }

    [Fact]
    public async Task An_edit_is_applied_after_approval()
    {
        NewsItem item = SeedOld("a.png");
        SeedFiles("a.png");
        ChangeRequest request = UpdateRequest(item.Id, Payload("a.png"));

        await Apply(request);

        Assert.True(await _applier.IsAlreadyAppliedAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task An_edit_of_a_missing_item_is_not_applied()
    {
        Assert.False(await _applier.IsAlreadyAppliedAsync(UpdateRequest(999, Payload()), CancellationToken.None));
    }

    [Fact]
    public async Task A_delete_is_applied_only_when_the_item_is_gone()
    {
        NewsItem item = SeedOld("a.png");
        ChangeRequest request = DeleteRequest(item.Id);

        Assert.False(await _applier.IsAlreadyAppliedAsync(request, CancellationToken.None));

        await Apply(request);

        Assert.True(await _applier.IsAlreadyAppliedAsync(request, CancellationToken.None));
    }

    // Admin preview

    [Fact]
    public void Lists_every_file_of_the_request()
    {
        IReadOnlyList<RequestFile> files = _applier.GetFiles(Request(42, Payload("a.png", "b.png")));

        Assert.Equal(
            [new RequestFile("a.png", "original-a.png", "image/png"), new RequestFile("b.png", "original-b.png", "image/png")],
            files);
    }

    [Fact]
    public void Lists_nothing_for_a_request_without_files_or_a_broken_payload()
    {
        Assert.Empty(_applier.GetFiles(Request(42, Payload())));
        Assert.Empty(_applier.GetFiles(Request(42, "{ not json")));
    }

    [Fact]
    public void An_edit_lists_the_kept_and_the_new_files()
    {
        IReadOnlyList<RequestFile> files = _applier.GetFiles(UpdateRequest(5, Payload("a.png", "c.png")));

        Assert.Equal(["a.png", "c.png"], files.Select(file => file.StoredFileName));
    }

    [Fact]
    public void A_delete_lists_no_files()
    {
        Assert.Empty(_applier.GetFiles(DeleteRequest(5)));
    }

    // Helpers

    // A published item with OLD texts, published before the request was made.
    private NewsItem SeedOld(params string[] storedFileNames) => _news.Seed(
        new LocalizedText("old en", "old es", "old fr"),
        new LocalizedText("old en", "old es", "old fr"),
        RequestTime.AddDays(-1),
        storedFileNames);

    private void SeedFiles(params string[] storedFileNames)
    {
        foreach (string name in storedFileNames)
        {
            _files.Seed(name);
        }
    }

    private Task Apply(ChangeRequest request) => _applier.ApplyAsync(request, CancellationToken.None);

    private static ChangeRequest UpdateRequest(int newsId, string? payload) =>
        Request(42, payload, ChangeType.Update, newsId);

    private static ChangeRequest DeleteRequest(int? newsId) => Request(42, null, ChangeType.Delete, newsId);

    private static ChangeRequest Request(
        int id, string? payloadJson, ChangeType type = ChangeType.Create, int? targetId = null) => new()
    {
        Id = id,
        TargetType = ChangeTarget.News,
        Type = type,
        TargetId = targetId,
        PayloadJson = payloadJson,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = RequestTime
    };

    // Written with the same JSON settings the submitter uses.
    private static string Payload(params string[] storedFileNames) => JsonSerializer.Serialize(
        new NewsSubmission
        {
            Title = Title,
            Text = Text,
            Files = storedFileNames.Select(name => new MediaFile(name, "original-" + name, "image/png")).ToList()
        },
        ChangeRequestJson.Options);
}