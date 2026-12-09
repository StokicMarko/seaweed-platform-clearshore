using ApiContracts.ChangeRequests;

namespace Dashboard.Services.MyRequests;

public static class MyRequestRules
{
    public static bool IsMedia(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "Media", StringComparison.OrdinalIgnoreCase);

    public static bool IsNews(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "News", StringComparison.OrdinalIgnoreCase);

    public static bool CanEdit(ChangeRequestDto request) =>
        (IsMedia(request) || IsNews(request)) &&
        string.Equals(request.Status, "Returned", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(request.Type, "Delete", StringComparison.OrdinalIgnoreCase);

    public static string EditHref(ChangeRequestDto request) =>
        IsNews(request)
            ? $"my-requests/{request.Id}/edit-news"
            : $"my-requests/{request.Id}/edit";
}
