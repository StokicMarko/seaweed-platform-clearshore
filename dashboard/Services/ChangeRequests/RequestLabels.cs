namespace Dashboard.Services.ChangeRequests;

public static class RequestLabels
{
    public static string Content(string targetType) => targetType switch
    {
        "Media" => "Media",
        "News" => "News",
        "CountryDeployment" => "Country",
        "ReferenceAdjustment" => "Totals",
        _ => targetType
    };

    public static string Change(string type) => type.ToLowerInvariant() switch
    {
        "create" => "Add",
        "update" => "Edit",
        "delete" => "Delete",
        _ => type
    };

    public static string Status(string status) => status.ToLowerInvariant() switch
    {
        "pending" => "Waiting for review",
        "returned" => "Returned for correction",
        "approved" => "Published",
        "rejected" => "Declined",
        _ => status
    };
}
