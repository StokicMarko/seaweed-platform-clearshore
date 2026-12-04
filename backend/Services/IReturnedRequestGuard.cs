using Entities;

namespace Services;

/// The rules every resubmit shares (media, news, country...): it is my request, it was returned, and it is the right target type.
public interface IReturnedRequestGuard
{
    /// Returns the request when the current user may edit and resubmit it.
    /// Throws NotFoundException (not mine) or ValidationFailedException (not Returned, a delete, or another target type).
    Task<ChangeRequest> GetEditableAsync(int id, ChangeTarget expectedTarget);
}