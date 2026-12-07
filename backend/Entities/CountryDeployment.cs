namespace Entities;

/// One country and its deployment figures. 
public class CountryDeployment
{
    public int Id { get; set; }
    public required string CountryCode { get; set; }
    public required LocalizedText Name { get; set; }
    public decimal KilometersOfMesh { get; set; }
    public int NumberOfDevices { get; set; }
    public string? PhotoStoredFileName { get; set; }
    public required LocalizedText Info { get; set; }
    
    /// The map shows a country only when it has mesh or devices. 0 km and 0 devices = not on the map.
    public bool IsOnMap => KilometersOfMesh > 0 || NumberOfDevices > 0;
}