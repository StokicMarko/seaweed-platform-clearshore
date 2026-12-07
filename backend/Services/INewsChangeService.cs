using Entities;

namespace Services;

/// Manage News (UC02): staff propose to edit or delete an existing news item; a Main Admin approves later.
/// Nothing here changes the news item itself.
public interface INewsChangeService
{
    /// Throws NotFoundException when the item does not exist, OpenRequestExistsException when it has an open request.
    Task EnsureCanChangeAsync(int newsId);

    /// Checks the rules, stores the new files and creates a pending Update request.
    /// The payload holds the files that are kept (from the published item) plus the new files.
    /// Throws ValidationFailedException listing every problem (ALT1, ALT2).
    Task<ChangeRequest> SubmitUpdateAsync(int newsId, UpdateNewsCommand command, CancellationToken cancellationToken);

    /// Creates a pending Delete request.
    Task<ChangeRequest> SubmitDeleteAsync(int newsId);

    /// The news items that have an open request (pending or returned), for the list in the dashboard.
    Task<List<ChangeRequest>> GetOpenRequestsAsync();
}