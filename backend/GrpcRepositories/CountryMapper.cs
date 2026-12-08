using Entities;

namespace GrpcRepositories;

// Only converts. No calls, no rules 
internal static class CountryMapper
{
    // gRPC reply to entity
    public static CountryDeployment ToEntity(Generated.CountryDeployment country) => new()
    {
        Id = country.Id,
        CountryCode = country.CountryCode,
        Name = CommonMapper.ToEntity(country.Name),      // reused, not copied
        KilometersOfMesh = (decimal)country.KilometersOfMesh,
        NumberOfDevices = country.NumberOfDevices,
        // optional (proto) : not set = no photo = null
        PhotoStoredFileName = country.HasPhotoStoredFileName ? country.PhotoStoredFileName : null,
        Info = CommonMapper.ToEntity(country.Info)       // reused
    };

    // entity to gRPC request. The photo is already saved, only its name is sent.
    public static Generated.UpdateCountryDeploymentRequest ToUpdateRequest(
        int id, CountryDeploymentSubmission submission)
    {
        Generated.UpdateCountryDeploymentRequest request = new()
        {
            Id = id,                                           // comes from the change request target id
            KilometersOfMesh = (double)submission.KilometersOfMesh,
            NumberOfDevices = submission.NumberOfDevices,
            Info = CommonMapper.ToProto(submission.Info)       // reused
        };

      
        if (submission.PhotoStoredFileName is not null)
        {
            request.PhotoStoredFileName = submission.PhotoStoredFileName;
        }

        return request;
    }
}