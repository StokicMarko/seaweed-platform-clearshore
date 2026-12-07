namespace ApiContracts.ChangeRequests;

/// Tells the dashboard that an item (media, news, ...) has a request waiting (Pending) or sent back (Returned).
/// Only the item id and a status, never the proposed data. Used by Media and News.
public class OpenRequestDto
{
    public int ItemId { get; set; }
    public required string Status { get; set; }
}