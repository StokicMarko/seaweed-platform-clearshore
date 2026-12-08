using GrpcRepositories;
using GrpcRepositories.Generated;
using RepositoryContracts;
using Services;

namespace WebApi.Registration;

/// Everything the reference adjustment feature needs in one place. Program.cs only calls AddReference.
public static class ReferenceRegistration
{
    public static IServiceCollection AddReference(this IServiceCollection services, Uri dataServerAddress)
    {
        services.AddGrpcClient<ReferenceData.ReferenceDataClient>(options => options.Address = dataServerAddress);
        services.AddScoped<IReferenceRepository, ReferenceGrpcRepository>();

        // UC07: staff submit an adjustment.
        services.AddScoped<IReferenceAdjustmentService, ReferenceAdjustmentService>();

        // UC10: found by the registry through its target type.
        services.AddScoped<IChangeRequestApplier, ReferenceAdjustmentChangeRequestApplier>();

        return services;
    }
}