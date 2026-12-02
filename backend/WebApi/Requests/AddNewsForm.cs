namespace WebApi.Requests;

/// The multipart form sent by the dashboard. Flat fields, a form cannot send nested objects.
/// The text fields are nullable on purpose: the service reports missing values as validation errors.
public class AddNewsForm
{
    /// 0 to many files, all sent under the field name "Files".
    public List<IFormFile> Files { get; set; } = [];

    public string? TitleEn { get; set; }
    public string? TitleEs { get; set; }
    public string? TitleFr { get; set; }

    public string? TextEn { get; set; }
    public string? TextEs { get; set; }
    public string? TextFr { get; set; }
}