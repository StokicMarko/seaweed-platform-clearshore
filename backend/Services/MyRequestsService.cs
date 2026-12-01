using Entities;
using RepositoryContracts;

namespace Services;

// Business rules for My requests (tier 2). Staff
public class MyRequestsService(
    IMyRequestsRepository myRequestsRepository,        // list by requester
    IChangeRequestRepository changeRequestRepository,  // read one request
    IChangeRequestApplierRegistry applierRegistry,     // knows each request's files
    IFileRepository fileRepository,                    // reads stored files
    ICurrentUser currentUser) : IMyRequestsService     
{
    // User id from the server (ICurrentUser) (never dashboard), nobody can ask for another person's list.
    public Task<List<ChangeRequest>> GetManyAsync() =>
        myRequestsRepository.GetByRequesterAsync(currentUser.Id);

    public async Task<ChangeRequest> GetSingleAsync(int id)
    {
        ChangeRequest request = await changeRequestRepository.GetSingleAsync(id);

        if (request.RequestedBy != currentUser.Id)
        {
            throw new NotFoundException($"Change request {id} not found.");
        }

        return request;
    }

    public async Task<RequestFile> GetFileAsync(int id, string storedFileName)
    {
        // Reuses the method above, so the owner rule is checked here too.
        ChangeRequest request = await GetSingleAsync(id);
        return applierRegistry.FindFile(request, storedFileName);
    }

    public async Task CopyFileToAsync(int id, string storedFileName, Stream destination,
        CancellationToken cancellationToken)
    {
        RequestFile file = await GetFileAsync(id, storedFileName);
        await fileRepository.CopyToAsync(file.StoredFileName, destination, cancellationToken);
    }
}