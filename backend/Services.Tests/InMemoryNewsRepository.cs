using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = a simple stand-in, so tests need no Java or database.
// Acts like the data server for news:
// - Create returns the existing item for the same source request id (so approving twice is safe).
// - GetSingle returns a copy, like the real server, so a later Update does not change what the caller already read.
// - GetSingle and Update throw NotFoundException for an id that does not exist.
// - Delete of an id that does not exist is not an error (so repeating it is safe).
public class InMemoryNewsRepository : INewsRepository
{
    private readonly List<NewsItem> _items = [];
    private readonly Dictionary<int, NewsItem> _bySourceRequest = [];
    private int _nextId = 100;

    public IReadOnlyList<NewsItem> Items => _items;

    // Every source request id the applier sent, in order.
    public List<int> CreateCalls { get; } = [];

    // Puts a published news item in the "database" before the test starts.
    public NewsItem Seed(LocalizedText title, LocalizedText text, DateTimeOffset publishedAt,
        params string[] storedFileNames)
    {
        NewsItem news = new()
        {
            Id = _nextId++,
            Title = title,
            Text = text,
            Files = storedFileNames.Select(name => new MediaFile(name, "original-" + name, "image/png")).ToList(),
            PublishedAt = publishedAt,
            UpdatedAt = publishedAt
        };
        _items.Add(news);
        return news;
    }

    public Task<List<NewsItem>> GetManyAsync() => Task.FromResult(_items.ToList());

    public Task<NewsItem> CreateAsync(NewsSubmission news, int sourceRequestId)
    {
        CreateCalls.Add(sourceRequestId);

        if (_bySourceRequest.TryGetValue(sourceRequestId, out NewsItem? existing))
        {
            return Task.FromResult(existing);
        }

        NewsItem created = new()
        {
            Id = _nextId++,
            Title = news.Title,
            Text = news.Text,
            Files = [.. news.Files],
            PublishedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _items.Add(created);
        _bySourceRequest[sourceRequestId] = created;
        return Task.FromResult(created);
    }

    public Task<NewsItem> GetSingleAsync(int id) => Task.FromResult(Copy(Find(id)));

    public Task<NewsItem> UpdateAsync(int id, NewsSubmission news)
    {
        NewsItem item = Find(id);
        item.Title = news.Title;
        item.Text = news.Text;
        item.Files = [.. news.Files];
        item.UpdatedAt = DateTimeOffset.UtcNow;
        return Task.FromResult(Copy(item));
    }

    public Task DeleteAsync(int id)
    {
        _items.RemoveAll(item => item.Id == id);
        return Task.CompletedTask;
    }

    private NewsItem Find(int id) =>
        _items.FirstOrDefault(item => item.Id == id) ?? throw new NotFoundException("News not found.");

    private static NewsItem Copy(NewsItem news) => new()
    {
        Id = news.Id,
        Title = news.Title,
        Text = news.Text,
        Files = [.. news.Files],
        PublishedAt = news.PublishedAt,
        UpdatedAt = news.UpdatedAt
    };
}