using System.Text.Json;
using Entities;
using RepositoryContracts;

namespace Services;

public class ChangeRequestSubmitter(
    IChangeRequestRepository changeRequestRepository,
    IFileRepository fileRepository,
    ICurrentUser currentUser,
    IOpenRequestGuard openRequestGuard) : IChangeRequestSubmitter
{
    public async Task<ChangeRequest> SubmitAsync<TPayload>(
        ChangeTarget target,
        ChangeType type,
        int? targetId,
        TPayload? payload,
        IReadOnlyCollection<string> storedFileNames)
    {
        try
        {
            ChangeRequest request = new()
            {
                TargetType = target,
                Type = type,
                TargetId = targetId,
                PayloadJson = payload is null ? null : JsonSerializer.Serialize(payload, ChangeRequestJson.Options),
                Status = ChangeStatus.Pending,
                RequestedBy = currentUser.Id
            };

            return await changeRequestRepository.CreateAsync(request);
        }
        catch (Exception error)
        {
            // The request was not saved, so the stored files would be left behind. Remove them.
            // If the cleanup fails too, the original error is kept (most useful).
            await fileRepository.TryDeleteAllAsync(storedFileNames);

            // Another request for this item won the race and the unique index stopped this one.
            // Ask the guard, so the caller gets the usual OpenRequestExistsException (409) with the real request id.
            // If that request is gone already, the original error is rethrown below.
            if (error is AlreadyExistsException && targetId is { } id)
            {
                await openRequestGuard.EnsureNoOpenRequestAsync(target, id);
            }

            throw;
        }
    }
}