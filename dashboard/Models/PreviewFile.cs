namespace Dashboard.Models;

public sealed record PreviewFile(
    string Key,
    string FileName,
    string ContentType,
    string Url)
{
    public bool IsImage => ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    public bool IsVideo => ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase);
}
