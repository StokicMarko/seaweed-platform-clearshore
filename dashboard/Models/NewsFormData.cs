using ApiContracts.Media;

namespace Dashboard.Models;

public class NewsFormData
{
    public string TitleEn { get; set; } = "";
    public string TitleEs { get; set; } = "";
    public string TitleFr { get; set; } = "";

    public string TextEn { get; set; } = "";
    public string TextEs { get; set; } = "";
    public string TextFr { get; set; } = "";

    public static List<MediaUploadRuleDto> AllowedRules(IEnumerable<MediaUploadRuleDto> rules)
    {
        return rules
            .Where(rule => rule.MediaType != "Model3D")
            .ToList();
    }

    public NewsFormData Copy()
    {
        return new NewsFormData
        {
            TitleEn = TitleEn,
            TitleEs = TitleEs,
            TitleFr = TitleFr,
            TextEn = TextEn,
            TextEs = TextEs,
            TextFr = TextFr
        };
    }

    public bool IsSameAs(NewsFormData other)
    {
        return FormText.Same(TitleEn, other.TitleEn) &&
               FormText.Same(TitleEs, other.TitleEs) &&
               FormText.Same(TitleFr, other.TitleFr) &&
               FormText.Same(TextEn, other.TextEn) &&
               FormText.Same(TextEs, other.TextEs) &&
               FormText.Same(TextFr, other.TextFr);
    }

    public Dictionary<string, string> Validate(
        IReadOnlyList<(string Name, long Size)> files,
        IReadOnlyList<MediaUploadRuleDto> rules,
        int maxFiles)
    {
        Dictionary<string, string> errors = new();

        if (files.Count > maxFiles)
        {
            errors["files"] = $"Choose at most {maxFiles} files.";
        }
        else
        {
            foreach ((string name, long size) in files)
            {
                string? fileError = UploadFileCheck.Check(name, size, rules);

                if (fileError is not null)
                {
                    errors["files"] = $"{name}: {fileError}";
                    break;
                }
            }
        }

        Required(TitleEn, "title-en", "Enter the English title.", errors);
        Required(TitleEs, "title-es", "Enter the Spanish title.", errors);
        Required(TitleFr, "title-fr", "Enter the French title.", errors);

        Required(TextEn, "text-en", "Enter the English news text.", errors);
        Required(TextEs, "text-es", "Enter the Spanish news text.", errors);
        Required(TextFr, "text-fr", "Enter the French news text.", errors);

        return errors;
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
