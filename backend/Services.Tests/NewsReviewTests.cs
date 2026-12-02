using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

public class NewsReviewTests
{
    private static readonly DateTimeOffset RequestTime = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly LocalizedText Title = new("t en", "t es", "t fr");
    private static readonly LocalizedText Text = new("b en", "b es", "b fr");

    private readonly InMemoryNewsRepository _news = new();
    private readonly InMemoryFileRepository _files = new();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Approve_publishes_the_news_with_all_its_files_and_erases_the_request(int fileCount)
    {
        string[] names = Names(fileCount);
        OneRequestRepository requests = new(Request(9, Payload(names)));

        await Service(requests).ApproveAsync(9);

        NewsItem published = Assert.Single(_news.Items);
        Assert.Equal(names, published.Files.Select(file => file.StoredFileName));
        Assert.Equal([9], _news.CreateCalls);
        Assert.True(requests.Deleted);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Decline_deletes_all_the_files_and_erases_the_request(int fileCount)
    {
        string[] names = Names(fileCount);
        foreach (string name in names)
        {
            _files.Seed(name);
        }

        OneRequestRepository requests = new(Request(9, Payload(names)));

        await Service(requests).DeclineAsync(9);

        Assert.All(names, name => Assert.False(_files.Exists(name)));
        Assert.Empty(_news.Items);
        Assert.True(requests.Deleted);
    }

    [Fact]
    public async Task Decline_is_refused_when_a_published_news_item_uses_a_file()
    {
        // The approval worked but the request was not erased. Declining now would delete a published file.
        _files.Seed("a.png");
        _files.Seed("b.png");
        _news.Seed(Title, Text, RequestTime.AddMinutes(1), "a.png", "b.png");
        OneRequestRepository requests = new(Request(9, Payload("a.png", "b.png")));

        await Assert.ThrowsAsync<ValidationFailedException>(() => Service(requests).DeclineAsync(9));

        Assert.False(requests.Deleted);
        Assert.True(_files.Exists("a.png"));
        Assert.True(_files.Exists("b.png"));
        Assert.Empty(_files.DeleteAttempts);
    }

    // DI by hand. Media and news appliers are both registered: the review service is the same for both.
    private ChangeRequestReviewService Service(OneRequestRepository requests) =>
        new(requests,
            new ChangeRequestApplierRegistry(
            [
                new MediaChangeRequestApplier(new PublishedMediaRepository(), _files),
                new NewsChangeRequestApplier(_news, _files)
            ]),
            _files,
            new AdminUser());

    private static string[] Names(int count) => Enumerable.Range(0, count).Select(i => $"file-{i}.png").ToArray();

    private static ChangeRequest Request(int id, string payloadJson) => new()
    {
        Id = id,
        TargetType = ChangeTarget.News,
        Type = ChangeType.Create,
        PayloadJson = payloadJson,
        Status = ChangeStatus.Pending,
        RequestedBy = 7,
        CreatedAt = RequestTime
    };

    private static string Payload(params string[] storedFileNames) => JsonSerializer.Serialize(
        new NewsSubmission
        {
            Title = Title,
            Text = Text,
            Files = storedFileNames.Select(name => new MediaFile(name, "original-" + name, "image/png")).ToList()
        },
        ChangeRequestJson.Options);
}