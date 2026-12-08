using Entities;

namespace Services;

/// Edit a country (UC06): staff propose new figures, photo and info text
public interface ICountryChangeService
{
    /// OpenRequestExistsException when it already has an open request.
    Task EnsureCanChangeAsync(int countryId);

    /// Checks the rules, stores a new photo if one was sent, and creates a pending Update request.
    Task<ChangeRequest> SubmitUpdateAsync(int countryId, UpdateCountryCommand command, CancellationToken cancellationToken);
    
    /// The countries that have an open request (pending or returned), for the badge in the dashboard list (add it, was a gap)
    Task<List<ChangeRequest>> GetOpenRequestsAsync();
}

