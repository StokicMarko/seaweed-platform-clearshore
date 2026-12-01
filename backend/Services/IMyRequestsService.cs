using Entities;

namespace Services;

// My requests (staff)
// - correction | controller depends on this interface, not on the class (D).
public interface IMyRequestsService
{
    // All requests made by the current user.
    Task<List<ChangeRequest>> GetManyAsync();

    // One request, only if the current user made it.
    Task<ChangeRequest> GetSingleAsync(int id);

    // Information about one file of my request (name and content type).
    Task<RequestFile> GetFileAsync(int id, string storedFileName);

    // Writes the file into the destination stream.
    Task CopyFileToAsync(int id, string storedFileName, Stream destination,
        CancellationToken cancellationToken);
}