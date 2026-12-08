using Entities;
using RepositoryContracts;

namespace Services;

/// Helpers built on ICountryRepository, so the repository contract stays small.
/// Used by the applier and the submit service, so "find one country" is written once.
public static class CountryRepositoryExtensions
{
    // The data server has no "get one" call, so the list is searched here.
    public static async Task<CountryDeployment> GetSingleAsync(this ICountryRepository repository, int id)
    {
        List<CountryDeployment> countries = await repository.GetManyAsync();
        return countries.FirstOrDefault(country => country.Id == id)
               ?? throw new NotFoundException($"Country {id} not found.");
    }
}