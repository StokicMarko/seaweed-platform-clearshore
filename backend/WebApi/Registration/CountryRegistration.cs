using GrpcRepositories;
using GrpcRepositories.Generated;
using RepositoryContracts;
using Services;

namespace WebApi.Registration;

/// Everything the country feature needs in one place. Program.cs only calls AddCountry.
/// (DI: each class asks for an interface in its constructor, and one place decides which real class it gets)

public static class CountryRegistration
{
    public static IServiceCollection AddCountry(this IServiceCollection services, Uri dataServerAddress)
    {
        // The gRPC client that talks to the Java data server (tier 3).
        services.AddGrpcClient<CountryData.CountryDataClient>(options => options.Address = dataServerAddress);

        // Services depend on the interface only; this line decides it is the gRPC one.
        services.AddScoped<ICountryRepository, CountryGrpcRepository>();

        // UC06: staff submit an edit.
        services.AddScoped<ICountryChangeService, CountryChangeService>();
        
        // UC08: staff fix and resubmit a returned country request.
        services.AddScoped<ICountryResubmitService, CountryResubmitService>();

        // UC10: the registry finds this applier by its target type, so the review service is not changed (open-closed).
        services.AddScoped<IChangeRequestApplier, CountryChangeRequestApplier>();

        return services;
    }
}