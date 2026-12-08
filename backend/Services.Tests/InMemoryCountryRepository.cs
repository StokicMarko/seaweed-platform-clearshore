using Entities;
using RepositoryContracts;

namespace Services.Tests;

// Fake = stand-in.
// Acts like the data server for countries: Update replaces ALL the data of one deployment,
// so applying twice is safe. Reading gives copies, like a real database.
public class InMemoryCountryRepository : ICountryRepository
{
    private readonly List<CountryDeployment> _items = [];
    private int _nextId = 1;

    // Every id the applier asked to update, in order.
    public List<int> UpdateCalls { get; } = [];

    // Puts a country in the "database" before the test starts.
    // Default = a seeded country: 0 km, 0 devices, no photo, empty info.
    public CountryDeployment Seed(string code = "DK", decimal kilometers = 0, int devices = 0,
        string? photo = null, LocalizedText? info = null)
    {
        CountryDeployment deployment = new()
        {
            Id = _nextId++,
            CountryCode = code,
            Name = new LocalizedText(code, code, code),
            KilometersOfMesh = kilometers,
            NumberOfDevices = devices,
            PhotoStoredFileName = photo,
            Info = info ?? new LocalizedText("", "", "")
        };
        _items.Add(deployment);
        return Copy(deployment);
    }

    public Task<List<CountryDeployment>> GetManyAsync() =>
        Task.FromResult(_items.Select(Copy).ToList());

    public Task<CountryDeployment> UpdateAsync(int id, CountryDeploymentSubmission submission)
    {
        UpdateCalls.Add(id);

        CountryDeployment current = _items.FirstOrDefault(item => item.Id == id)
            ?? throw new NotFoundException("Country deployment not found.");

        // Replaces all the data, like the Java server: no photo in the submission = no photo after.
        current.KilometersOfMesh = submission.KilometersOfMesh;
        current.NumberOfDevices = submission.NumberOfDevices;
        current.PhotoStoredFileName = submission.PhotoStoredFileName;
        current.Info = submission.Info;

        return Task.FromResult(Copy(current));
    }

    private static CountryDeployment Copy(CountryDeployment source) => new()
    {
        Id = source.Id,
        CountryCode = source.CountryCode,
        Name = source.Name,
        KilometersOfMesh = source.KilometersOfMesh,
        NumberOfDevices = source.NumberOfDevices,
        PhotoStoredFileName = source.PhotoStoredFileName,
        Info = source.Info
    };
}