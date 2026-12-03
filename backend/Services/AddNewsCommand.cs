using Entities;

namespace Services;

/// Everything the service needs to submit a news item for approval (UC01).
/// Nullable on purpose: the service reports missing values as validation errors.
public class AddNewsCommand
{
    public LocalizedText? Title { get; set; }
    public LocalizedText? Text { get; set; }

    /// 0 to many files.
    public List<NewsUploadFile> Files { get; set; } = [];
}