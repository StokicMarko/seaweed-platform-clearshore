using Entities;

namespace Services;

/// Add News (UC01): staff propose a news item, the Main Admin approves it later.
public interface INewsSubmissionService
{
    /// Checks the rules, stores the files and creates a pending change request.
    /// Throws ValidationFailedException when a rule is broken, listing every problem.
    /// If one file cannot be saved, the files already saved are deleted.
    Task<ChangeRequest> SubmitAsync(AddNewsCommand command, CancellationToken cancellationToken);
}