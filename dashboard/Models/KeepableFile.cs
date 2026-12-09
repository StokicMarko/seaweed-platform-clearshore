namespace Dashboard.Models;

public sealed record KeepableFile(
    string StoredFileName,
    string FileName,
    string ContentType,
    string Url)
{
    public bool IsImage => ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
}
