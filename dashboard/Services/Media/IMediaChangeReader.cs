using ApiContracts.Media;

namespace Dashboard.Services.Media;

public interface IMediaChangeReader
{
    Task<List<OpenMediaRequestDto>> GetOpenRequestsAsync(
        CancellationToken cancellationToken = default);

    Task EnsureCanChangeAsync(
        int mediaId,
        CancellationToken cancellationToken = default);
}