using Entities;
using RepositoryContracts;

namespace Services;

// Admin preview and My requests, rule written once.
public static class RequestFileLookup
{
    // Returns the file only if it belongs to this request.
    // Stops user -> opening any stored file just by typing its name.
    public static RequestFile FindFile(
        this IChangeRequestApplierRegistry registry, ChangeRequest request, string storedFileName)
        //"this" let call it as applierRegistry.FindFile(...),  without changing the registry interface or its class.
    {
        // Only the applier of this target type can read the payload.
        IChangeRequestApplier applier = registry.GetFor(request.TargetType);

        // First matching file, or null when there is none.
        RequestFile? file = applier.GetFiles(request)
            .FirstOrDefault(f => f.StoredFileName == storedFileName);

        return file ?? throw new NotFoundException("That file does not belong to this request.");
    }
}