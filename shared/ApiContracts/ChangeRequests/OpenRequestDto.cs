namespace ApiContracts.ChangeRequests;

/// Tells the dashboard that an item (media, news, ...) has a request waiting (Pending) or sent back (Returned).
public class OpenRequestDto
{
    public int ItemId { get; set; }
    public int RequestId { get; set; }
    public int RequestedBy { get; set; }
    public required string Status { get; set; }
}