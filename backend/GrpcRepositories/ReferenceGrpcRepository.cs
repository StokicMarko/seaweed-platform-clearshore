using Entities;
using RepositoryContracts;

namespace GrpcRepositories;

public class ReferenceGrpcRepository(Generated.ReferenceData.ReferenceDataClient client) : IReferenceRepository
{
    public Task<ReferenceTotal> GetTotalAsync() =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ReferenceTotal reply = await client.GetTotalAsync(new Google.Protobuf.WellKnownTypes.Empty());
            return ReferenceMapper.ToEntity(reply);
        });

    // Safe to repeat: the data server returns the same adjustment for the same sourceRequestId.
    public Task<ReferenceAdjustment> CreateAdjustmentAsync(ReferenceAdjustmentSubmission submission, int sourceRequestId) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ReferenceAdjustment reply =
                await client.CreateAdjustmentAsync(ReferenceMapper.ToCreateRequest(submission, sourceRequestId));
            return ReferenceMapper.ToEntity(reply);
        });

    // NOT_FOUND from the data server just means "not applied", so it becomes null here.
    public async Task<ReferenceAdjustment?> FindAdjustmentBySourceRequestAsync(int sourceRequestId)
    {
        try
        {
            return await GrpcCall.RunAsync(async () =>
            {
                Generated.ReferenceAdjustment reply = await client.GetAdjustmentBySourceRequestAsync(
                    new Generated.ReferenceSourceRequest { Id = sourceRequestId });
                return ReferenceMapper.ToEntity(reply);
            });
        }
        catch (NotFoundException)
        {
            return null;
        }
    }
}