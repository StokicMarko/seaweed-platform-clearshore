using Entities;
using RepositoryContracts;

namespace GrpcRepositories;

// Talks to the data server and translates its errors.(s)
// The gRPC client comes in through the constructor (D): no "new", so the tests can swap it. (trying to remember solid)
public class CountryGrpcRepository(Generated.CountryData.CountryDataClient client) : ICountryRepository
{
    public Task<List<CountryDeployment>> GetManyAsync() =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.CountryDeploymentList reply =
                await client.GetManyAsync(new Google.Protobuf.WellKnownTypes.Empty());
            return reply.Items.Select(CountryMapper.ToEntity).ToList();
        });

    // data server stores exactly what it is given (full replace), so repeating this call is safe.
    public Task<CountryDeployment> UpdateAsync(int id, CountryDeploymentSubmission submission) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.CountryDeployment reply =
                await client.UpdateAsync(CountryMapper.ToUpdateRequest(id, submission));
            return CountryMapper.ToEntity(reply);
        });
}