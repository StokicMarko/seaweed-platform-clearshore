using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = stand-in for the data server.
// Total = sum of the countries + sum of the adjustments, like the reference_total view.
// Create returns the existing adjustment for the same source request id, so approving twice is safe.
public class InMemoryReferenceRepository(InMemoryCountryRepository countries) : IReferenceRepository
{
    private readonly List<ReferenceAdjustment> _items = [];
    private readonly Dictionary<int, ReferenceAdjustment> _bySourceRequest = [];
    private int _nextId = 1;

    public IReadOnlyList<ReferenceAdjustment> Items => _items;

    // Every source request id the applier sent, in order.
    public List<int> CreateCalls { get; } = [];

    // An adjustment that was approved before the test starts (no source request).
    public void SeedAdjustment(decimal kilometersChanged) =>
        _items.Add(new ReferenceAdjustment
        {
            Id = _nextId++, KilometersChanged = kilometersChanged, PublishedAt = DateTimeOffset.UtcNow
        });

    public async Task<ReferenceTotal> GetTotalAsync()
    {
        List<CountryDeployment> all = await countries.GetManyAsync();
        return new ReferenceTotal
        {
            TotalKm = all.Sum(country => country.KilometersOfMesh) + _items.Sum(item => item.KilometersChanged),
            YearsOfExperience = 19
        };
    }

    public Task<ReferenceAdjustment> CreateAdjustmentAsync(ReferenceAdjustmentSubmission submission, int sourceRequestId)
    {
        CreateCalls.Add(sourceRequestId);

        if (_bySourceRequest.TryGetValue(sourceRequestId, out ReferenceAdjustment? existing))
        {
            return Task.FromResult(existing);
        }

        ReferenceAdjustment created = new()
        {
            Id = _nextId++,
            KilometersChanged = submission.KilometersChanged,
            PublishedAt = DateTimeOffset.UtcNow
        };
        _items.Add(created);
        _bySourceRequest[sourceRequestId] = created;
        return Task.FromResult(created);
    }

    public Task<ReferenceAdjustment?> FindAdjustmentBySourceRequestAsync(int sourceRequestId) =>
        Task.FromResult(_bySourceRequest.GetValueOrDefault(sourceRequestId));
}