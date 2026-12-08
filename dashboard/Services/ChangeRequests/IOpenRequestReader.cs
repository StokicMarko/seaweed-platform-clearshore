using ApiContracts.ChangeRequests;

namespace Dashboard.Services.ChangeRequests;

public interface IOpenRequestReader
{
    Task<List<OpenRequestDto>> GetOpenRequestsAsync(
        string basePath,
        CancellationToken cancellationToken = default);

    Task EnsureCanChangeAsync(
        string basePath,
        int itemId,
        CancellationToken cancellationToken = default);
}
