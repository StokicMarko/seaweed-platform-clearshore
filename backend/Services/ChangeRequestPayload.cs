using System.Text.Json;
using Entities;

namespace Services;

/// Reads the JSON payload of a change request.
/// Every applier (and the resubmit service) uses this one class, with the same settings the submitter wrote it with.
public static class ChangeRequestPayload
{
    /// Throws ValidationFailedException when the payload is missing or not valid.
    public static TPayload Read<TPayload>(ChangeRequest request) where TPayload : class
    {
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            throw new ValidationFailedException(["The change request has no payload."]);
        }

        try
        {
            return JsonSerializer.Deserialize<TPayload>(request.PayloadJson, ChangeRequestJson.Options)
                   ?? throw new ValidationFailedException(["The change request payload is empty."]);
        }
        catch (JsonException)
        {
            throw new ValidationFailedException(["The change request payload is not valid."]);
        }
    }

    /// Same as Read, but returns null for a broken payload.
    /// For decline, preview and "already applied" checks: a broken payload must not stop the admin.
    public static TPayload? TryRead<TPayload>(ChangeRequest request) where TPayload : class
    {
        try
        {
            return Read<TPayload>(request);
        }
        catch (ValidationFailedException)
        {
            return null;
        }
    }
}