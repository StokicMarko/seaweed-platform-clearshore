using Entities;

namespace Services;

/// The raw input of the edit form (UC06), handed from the WebApi controller to the service.
/// Only carries data - same idea as: UpdateMediaCommand.
public class UpdateCountryCommand
{
    public decimal KilometersOfMesh { get; set; }
    public int NumberOfDevices { get; set; }
    public LocalizedText? Info { get; set; }

    /// True -->  photo stays. Ignored when new file is sent.
    /// No file & false --> the country ends up with no photo.
    public bool KeepPhoto { get; set; }

    // The new photo, if one was sent.
    public Stream? Content { get; set; }
    public string? FileName { get; set; }
    public long Length { get; set; }
    public string? ContentType { get; set; }
}