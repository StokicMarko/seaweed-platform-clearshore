namespace Dashboard.Models;

public sealed record KeepableFile(
    string StoredFileName,
    string FileName,
    string Url);
