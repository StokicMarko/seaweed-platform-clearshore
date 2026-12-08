using Entities;

namespace Services;

/// Adjust the reference total (UC07): staff add or subtract km that are not tied to a country.
public interface IReferenceAdjustmentService
{
    /// The current total (country data plus adjustments), shown before the adjustment is made.
    Task<ReferenceTotal> GetTotalAsync();

    /// OpenRequestExistsException when an adjustment is already waiting.
    Task EnsureCanChangeAsync();

    /// Checks ALT1 and ALT2 and creates a pending Create request.
    /// Throws ValidationFailedException (invalid number, or below the countries) or OpenRequestExistsException.
    Task<ChangeRequest> SubmitAsync(ReferenceAdjustmentCommand command, CancellationToken cancellationToken);
}