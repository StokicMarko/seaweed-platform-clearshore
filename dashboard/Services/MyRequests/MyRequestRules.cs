using ApiContracts.ChangeRequests;

namespace Dashboard.Services.MyRequests;

public static class MyRequestRules
{
    public static bool IsMedia(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "Media", StringComparison.OrdinalIgnoreCase);

    public static bool CanEdit(ChangeRequestDto request) =>
        IsMedia(request) &&
        string.Equals(request.Status, "Returned", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(request.Type, "Delete", StringComparison.OrdinalIgnoreCase);
}
