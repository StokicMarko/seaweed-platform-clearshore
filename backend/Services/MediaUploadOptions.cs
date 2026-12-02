using Entities;

namespace Services;

/// Upload rules per media type. (Filled from the "MediaUpload" section of appsettings.json, so limits can change without touching code.)
public class MediaUploadOptions
{
    public const string SectionName = "MediaUpload";

    // Room for the text fields of a form, on top of the files (+ 1 MB).
    private const long FormOverheadBytes = 1_048_576;

    public Dictionary<MediaType, MediaFileRule> Rules { get; set; } = new();

    /// Most files one news item can have.
    public int MaxFilesPerNews { get; set; } = 5;

    /// The biggest limit of all media types. The server must accept at least this many bytes ;p
    public long LargestFileBytes => Rules.Values.Select(rule => rule.MaxBytes).DefaultIfEmpty(0).Max();

    /// The biggest request with ONE file (a media upload). This is the limit for the whole server.
    public long SingleFileRequestBytes => LargestFileBytes + FormOverheadBytes;

    /// The biggest news request: the most files of the largest size, plus the text fields.
    /// Only the news endpoint is allowed this much.
    public long LargestRequestBytes => LargestFileBytes * Math.Max(1, MaxFilesPerNews) + FormOverheadBytes;
}