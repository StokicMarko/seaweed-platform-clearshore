using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = a simple stand-in, so tests need no Java or database.
// Acts like the data server for news: Create returns the existing item for the same source request id
// (so approving twice is safe).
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
        // Not built yet (#227). A test that calls one by mistake fails loudly.
        public Task<NewsItem> GetSingleAsync(int id) => throw new NotImplementedException();

        public Task<NewsItem> UpdateAsync(int id, NewsSubmission news) => throw new NotImplementedException();

        public Task DeleteAsync(int id) => throw new NotImplementedException();
}