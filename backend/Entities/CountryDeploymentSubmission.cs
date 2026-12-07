namespace Entities;

/// The proposed data of a country change request, stored as its JSON payload.
public class CountryDeploymentSubmission
{
    public required decimal KilometersOfMesh { get; set; }
    public required int NumberOfDevices { get; set; }
    // The final photo after approval. null = no photo.
    public string? PhotoStoredFileName { get; set; }

    // Set only when the photo is a NEW upload. A kept photo has only the stored name.
    // The admin preview and the decline use them.
    public string? PhotoOriginalFileName { get; set; }
    public string? PhotoContentType { get; set; }
    public required LocalizedText Info { get; set; }
    
    //no id since change request holds it in target id
    
    
}