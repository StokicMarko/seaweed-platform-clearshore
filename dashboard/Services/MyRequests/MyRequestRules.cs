using ApiContracts.ChangeRequests;

namespace Dashboard.Services.MyRequests;

public static class MyRequestRules
{
    public static bool IsMedia(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "Media", StringComparison.OrdinalIgnoreCase);

    public static bool IsNews(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "News", StringComparison.OrdinalIgnoreCase);

    public static bool IsCountry(ChangeRequestDto request) =>
        string.Equals(request.TargetType, "CountryDeployment", StringComparison.OrdinalIgnoreCase);

    public static string ContentName(string targetType) => targetType switch
    {
        "Media" => "Media",
        "News" => "News",
        "CountryDeployment" => "Country",
        "ReferenceAdjustment" => "Totals",
        _ => targetType
    };

    public static bool CanEdit(ChangeRequestDto request) =>
        (IsMedia(request) || IsNews(request) || IsCountry(request)) &&
        string.Equals(request.Status, "Returned", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(request.Type, "Delete", StringComparison.OrdinalIgnoreCase);

    public static string EditHref(ChangeRequestDto request)
    {
        if (IsNews(request))
        {
            return $"my-requests/{request.Id}/edit-news";
        }

        if (IsCountry(request))
        {
            return $"my-requests/{request.Id}/edit-country";
        }

        return $"my-requests/{request.Id}/edit";
    }
}
