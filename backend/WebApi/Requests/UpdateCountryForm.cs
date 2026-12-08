namespace WebApi.Requests;

///Form - editing a country (UC06).
/// Photo: a new file replaces it; no file and KeepPhoto true keeps it; no file and KeepPhoto false removes it.
public class UpdateCountryForm
{
    public decimal KilometersOfMesh { get; set; }
    public int NumberOfDevices { get; set; }

    public string? InfoEn { get; set; }
    public string? InfoEs { get; set; }
    public string? InfoFr { get; set; }

    public bool KeepPhoto { get; set; }
    public IFormFile? Photo { get; set; }
}