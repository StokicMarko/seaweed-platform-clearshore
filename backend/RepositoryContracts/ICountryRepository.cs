using Entities;

namespace RepositoryContracts;

public interface ICountryRepository //the rules depend on the interface >:)
{
    /// All countries with their deployment.
    Task<List<CountryDeployment>> GetManyAsync();

    /// Replaces the data of one deployment.
    Task<CountryDeployment> UpdateAsync(int id, CountryDeploymentSubmission submission);
}