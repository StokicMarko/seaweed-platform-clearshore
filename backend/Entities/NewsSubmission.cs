namespace Entities;

/// The proposed data of a news change request, stored as its JSON payload.
/// Used for Create and for Update (full replacement, news id in TargetId).
/// A Delete request has no payload, only the TargetId.
public class NewsSubmission
{
    public required LocalizedText Title { get; set; }
    public required LocalizedText Text { get; set; }
    public List<MediaFile> Files { get; set; } = [];
}