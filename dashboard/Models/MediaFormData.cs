using ApiContracts.Media;

namespace Dashboard.Models;

public class MediaFormData
{
    public string TitleEn { get; set; } = "";
    public string TitleEs { get; set; } = "";
    public string TitleFr { get; set; } = "";

    public string DescriptionEn { get; set; } = "";
    public string DescriptionEs { get; set; } = "";
    public string DescriptionFr { get; set; } = "";

    public HashSet<string> TechnologyTypes { get; set; } = new();

    public MediaFormData Copy()
    {
        return new MediaFormData
        {
            TitleEn = TitleEn,
            TitleEs = TitleEs,
            TitleFr = TitleFr,
            DescriptionEn = DescriptionEn,
            DescriptionEs = DescriptionEs,
            DescriptionFr = DescriptionFr,
            TechnologyTypes = new HashSet<string>(TechnologyTypes)
        };
    }

    public bool IsSameAs(MediaFormData other)
    {
        return FormText.Same(TitleEn, other.TitleEn) &&
               FormText.Same(TitleEs, other.TitleEs) &&
               FormText.Same(TitleFr, other.TitleFr) &&
               FormText.Same(DescriptionEn, other.DescriptionEn) &&
               FormText.Same(DescriptionEs, other.DescriptionEs) &&
               FormText.Same(DescriptionFr, other.DescriptionFr) &&
               TechnologyTypes.SetEquals(other.TechnologyTypes);
    }

    public Dictionary<string, string> Validate(
        string? fileName,
        long fileSize,
        IReadOnlyList<MediaUploadRuleDto> rules,
        IEnumerable<string> knownTypes,
        bool requireFile = true)
    {
        Dictionary<string, string> errors = new();

        // Add requires a file. Edit may retain the existing file.
        if (string.IsNullOrWhiteSpace(fileName))
        {
            if (requireFile)
            {
                errors["file"] = "Choose a picture, video or 3D model.";
            }
        }
        else
        {
            string? fileError = UploadFileCheck.Check(fileName, fileSize, rules);

            if (fileError is not null)
            {
                errors["file"] = fileError;
            }
        }

        // At least one available technology must be selected.
        if (TechnologyTypes.Count == 0)
        {
            errors["technologies"] = "Select at least one technology.";
        }

        HashSet<string> known = knownTypes.ToHashSet();

        if (TechnologyTypes.Any(type => !known.Contains(type)))
        {
            errors.TryAdd(
                "technologies",
                "One or more chosen technologies are no longer available. Use Try again above and choose again.");
        }

        Required(TitleEn, "title-en", "Enter the English title.", errors);
        Required(TitleEs, "title-es", "Enter the Spanish title.", errors);
        Required(TitleFr, "title-fr", "Enter the French title.", errors);

        // Descriptions are optional, but must be complete if supplied.
        bool hasDescription =
            !string.IsNullOrWhiteSpace(DescriptionEn) ||
            !string.IsNullOrWhiteSpace(DescriptionEs) ||
            !string.IsNullOrWhiteSpace(DescriptionFr);

        if (hasDescription)
        {
            Required(DescriptionEn, "description-en", "Enter the English description.", errors);
            Required(DescriptionEs, "description-es", "Enter the Spanish description.", errors);
            Required(DescriptionFr, "description-fr", "Enter the French description.", errors);
        }

        return errors;
    }

    public static MediaUploadRuleDto? FindRule(
        string name,
        IReadOnlyList<MediaUploadRuleDto> rules)
    {
        return UploadFileCheck.FindRule(name, rules);
    }

    private static void Required(
        string? value,
        string key,
        string message,
        Dictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = message;
        }
    }
}