namespace WebApi.Requests;

/// Multipart form for editing news. Same fields as adding, plus the files that are kept.
/// "Files" = NEW uploads only. "KeptFiles" = stored file names of the current files to keep (repeat the field).
public class UpdateNewsForm : AddNewsForm
{
    public List<string> KeptFiles { get; set; } = [];
}