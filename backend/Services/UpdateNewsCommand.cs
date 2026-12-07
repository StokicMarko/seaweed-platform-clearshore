using Entities;

namespace Services;

/// Everything needed to submit an edit of a news item (UC02).
/// Nullable texts on purpose: the service reports missing values as validation errors.
public class UpdateNewsCommand
{
    public LocalizedText? Title { get; set; }
    public LocalizedText? Text { get; set; }

    /// Stored file names of the CURRENT files the staff member keeps.
    /// A current file that is not listed here is removed when the request is approved.
    public List<string> KeptFiles { get; set; } = [];

    /// Newly uploaded files, 0 to many.
    public List<NewsUploadFile> NewFiles { get; set; } = [];
}