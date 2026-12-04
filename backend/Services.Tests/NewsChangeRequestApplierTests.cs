using System.Text.Json;
using Entities;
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

    // Apply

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

    [Theory]
    [InlineData(ChangeType.Update)]
    [InlineData(ChangeType.Delete)]
    public async Task Only_creating_news_is_supported(ChangeType type)
    {
        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            _applier.ApplyAsync(Request(42, Payload(), type), CancellationToken.None));

        Assert.Empty(_news.Items);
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

    // Helpers

    private static ChangeRequest Request(int id, string? payloadJson, ChangeType type = ChangeType.Create) => new()
    {
        Id = id,
        TargetType = ChangeTarget.News,
        Type = type,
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