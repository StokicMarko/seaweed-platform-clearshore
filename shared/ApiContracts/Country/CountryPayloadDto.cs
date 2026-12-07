namespace ApiContracts.Country;

/// The proposed data inside a country change request, for the review view.
/// payload names match CountryDeploymentSubmission, so the stored JSON reads straight into it :p
public class CountryPayloadDto //hold data, one use
{
    public required decimal KilometersOfMesh { get; set; }
    public required int NumberOfDevices { get; set; }
    public string? PhotoStoredFileName { get; set; }
    public required LocalizedTextDto Info { get; set; }
    
    /// Set only when staff uploaded a NEW photo (same names as CountryDeploymentSubmission :p).
    public string? PhotoOriginalFileName { get; set; }
    public string? PhotoContentType { get; set; }
}