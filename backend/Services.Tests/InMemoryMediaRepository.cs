using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = a simple stand in, so tests need no Java or database.
// Acts like the data server for media: keeps the items in a list and behaves like the real one.
// Create returns the existing item when the stored file name is already used (so approving twice is safe).
// GetSingle returns a copy, like the real server, so a later Update does not change what the caller already read.
// GetSingle, Update and Delete throw NotFoundException for an id that does not exist.
public class InMemoryMediaRepository : IMediaRepository
{
    private readonly List<Media> _items = [];
    private int _nextId = 100;

    public IReadOnlyList<Media> Items => _items;

    // Puts an item in the "database" before the test starts.
    public Media Seed(string storedFileName, int? id = null)
    {
        Media media = new()
        {
            Id = id ?? _nextId++,
            MediaType = MediaType.Image,
            Title = new LocalizedText("old en", "old es", "old fr"),
            OriginalFileName = "old-original.png",
            StoredFileName = storedFileName,
            ContentType = "image/png",
            PublishedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _items.Add(media);
        return media;
    }

    public Task<List<Media>> GetManyAsync(string? technologyType) => Task.FromResult(_items.ToList());

    // A copy, because the real data server sends a new object over the network every time.
    public Task<Media> GetSingleAsync(int id) => Task.FromResult(Copy(Find(id)));

    public Task<Media> CreateAsync(MediaSubmission submission)
    {
        // Same stored file name = same item. This is what makes a repeated approval safe.
        Media? existing = _items.FirstOrDefault(item => item.StoredFileName == submission.StoredFileName);
        if (existing is not null)
        {
            return Task.FromResult(existing);
        }

        Media created = new()
        {
            Id = _nextId++,
            MediaType = submission.MediaType ?? throw new InvalidOperationException("Media type is required."),
            Title = submission.Title,
            Description = submission.Description,
            OriginalFileName = submission.OriginalFileName ?? throw new InvalidOperationException("Original file name is required."),
            StoredFileName = submission.StoredFileName ?? throw new InvalidOperationException("Stored file name is required."),
            ContentType = submission.ContentType ?? throw new InvalidOperationException("Content type is required."),
            PublishedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _items.Add(created);
        return Task.FromResult(created);
    }

    public Task<Media> UpdateAsync(int id, MediaSubmission submission)
    {
        Media media = Find(id);

        media.Title = submission.Title;
        media.Description = submission.Description;

        // No file in the submission = the update keeps the current file.
        if (submission.StoredFileName is not null)
        {
            media.MediaType = submission.MediaType ?? media.MediaType;
            media.OriginalFileName = submission.OriginalFileName ?? media.OriginalFileName;
            media.StoredFileName = submission.StoredFileName;
            media.ContentType = submission.ContentType ?? media.ContentType;
        }

        media.UpdatedAt = DateTimeOffset.UtcNow;
        return Task.FromResult(media);
    }

    public Task DeleteAsync(int id)
    {
        _items.Remove(Find(id));
        return Task.CompletedTask;
    }

    // Not used by the applier.
    public Task CopyFileToAsync(int id, Stream destination, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    private Media Find(int id) =>
        _items.FirstOrDefault(item => item.Id == id) ?? throw new NotFoundException("Media not found.");

    private static Media Copy(Media media) => new()
    {
        Id = media.Id,
        Technologies = [.. media.Technologies],
        MediaType = media.MediaType,
        Title = media.Title,
        Description = media.Description,
        OriginalFileName = media.OriginalFileName,
        StoredFileName = media.StoredFileName,
        ContentType = media.ContentType,
        PublishedAt = media.PublishedAt,
        UpdatedAt = media.UpdatedAt
    };
}