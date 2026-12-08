using ApiContracts.ChangeRequests;

namespace Dashboard.Services.Media;

public interface IMediaChangeReader
{
    Task<List<OpenRequestDto>> GetOpenRequestsAsync(
        CancellationToken cancellationToken = default);

    Task EnsureCanChangeAsync(
        int mediaId,
        CancellationToken cancellationToken = default);
}