namespace Entities;

/// The proposed data of a country change request, stored as its JSON payload.
public class CountryDeploymentSubmission
{
    public required decimal KilometersOfMesh { get; set; }
    public required int NumberOfDevices { get; set; }
    public string? PhotoStoredFileName { get; set; }
    public required LocalizedText Info { get; set; }
    
    //no id since change request holds it in target id
}