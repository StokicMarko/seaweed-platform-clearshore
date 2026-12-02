namespace Services;

/// One file uploaded with a news form. Plain data with no HTTP types.
public class NewsUploadFile
{
    /// Read as a stream so large videos are not loaded into memory.
    public required Stream Content { get; set; }
    public required string FileName { get; set; }
    public long Length { get; set; }
    public string? ContentType { get; set; }
}