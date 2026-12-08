using Entities;

namespace Services;

/// Resubmit of a returned news request (UC08).
public interface INewsResubmitService
{
    Task<ChangeRequest> ResubmitAsync(int id, UpdateNewsCommand command, CancellationToken cancellationToken);
}