using Entities;

namespace Services;

/// Resubmit a returned COUNTRY request (UC08).
public interface ICountryResubmitService
{
    /// Replaces the proposed data of my returned request and makes it Pending again.
    ///             Throws NotFoundException (not my request) or ValidationFailedException (not returned, a delete, another target type, or invalid input).
    Task<ChangeRequest> ResubmitAsync(int id, UpdateCountryCommand command, CancellationToken cancellationToken);
}