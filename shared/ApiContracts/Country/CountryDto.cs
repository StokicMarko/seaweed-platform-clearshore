namespace ApiContracts.Country;

/// One country in the Manage countries list.
public class CountryDto ////hold data, one use
{
    public int Id { get; set; }
    public required string CountryCode { get; set; }
    public required LocalizedTextDto Name { get; set; }
    public decimal KilometersOfMesh { get; set; }
    public int NumberOfDevices { get; set; }
    public bool IsOnMap { get; set; } //worked by .NET, so the dashboard doesn't repeat the rule.
    public string? PhotoUrl { get; set; } //PhotoUrl is an address, not the stored name (like file url for media)
    public required LocalizedTextDto Info { get; set; }
}