using Entities;

namespace Services;

// Resubmit of a returned MEDIA request (UC08).
public interface IMediaResubmitService
{
    Task<ChangeRequest> ResubmitAsync(int id, UpdateMediaCommand command, CancellationToken cancellationToken);
}