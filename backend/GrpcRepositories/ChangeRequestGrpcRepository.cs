using Entities;
using RepositoryContracts;

namespace GrpcRepositories;

/// Stores change requests on the Java data server over gRPC.
public class ChangeRequestGrpcRepository(Generated.ChangeRequestData.ChangeRequestDataClient client)
    : IChangeRequestRepository, IMyRequestsRepository
{
    public Task<ChangeRequest> CreateAsync(ChangeRequest request) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ChangeRequest reply = await client.CreateAsync(ChangeRequestMapper.ToProto(request));
            return ChangeRequestMapper.ToEntity(reply);
        });

    public Task<List<ChangeRequest>> GetManyAsync(ChangeTarget? targetType, int? targetId, ChangeStatus? status) =>
        ListAsync(ChangeRequestMapper.ToGetManyRequest(targetType, targetId, status));

    public Task<ChangeRequest> GetSingleAsync(int id) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ChangeRequest reply = await client.GetSingleAsync(new Generated.ChangeRequestId { Id = id });
            return ChangeRequestMapper.ToEntity(reply);
        });

    public Task<ChangeRequest> UpdateStatusAsync(int id, ChangeStatus status) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ChangeRequest reply =
                await client.UpdateStatusAsync(ChangeRequestMapper.ToUpdateStatusRequest(id, status));
            return ChangeRequestMapper.ToEntity(reply);
        });

    public Task DeleteAsync(int id) =>
        GrpcCall.RunAsync(async () =>
        {
            await client.DeleteAsync(new Generated.ChangeRequestId { Id = id });
        });
    
    // Myrequests - same GetMany call, filtered only by the requester.
    public Task<List<ChangeRequest>> GetByRequesterAsync(int requestedBy) =>
        ListAsync(ChangeRequestMapper.ToGetManyRequest(null, null, null, requestedBy: requestedBy));

    // Resubmit: sends t new payload and status, returns the saved request.
    // GrpcCall turns gRPC errors into exceptions - NOT_FOUND --> NotFoundException, other errors become DataAccessException.
    public Task<ChangeRequest> UpdateAsync(int id, string payloadJson, ChangeStatus status) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ChangeRequest reply =
                await client.UpdateAsync(ChangeRequestMapper.ToUpdateRequest(id, payloadJson, status));
            return ChangeRequestMapper.ToEntity(reply);
        });

    // Shared by both list methods, so the call and the mapping are written once.
    private Task<List<ChangeRequest>> ListAsync(Generated.GetManyChangeRequestsRequest filter) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.ChangeRequestList reply = await client.GetManyAsync(filter);
            return reply.Items.Select(item => ChangeRequestMapper.ToEntity(item)).ToList();
        });

}