using ApiContracts.Media;

namespace Dashboard.Models;

public static class UploadFileCheck
{
    public static MediaUploadRuleDto? FindRule(
        string name,
        IReadOnlyList<MediaUploadRuleDto> rules)
    {
        string extension = Path.GetExtension(name);

        return rules.FirstOrDefault(rule =>
            rule.MaxBytes > 0 &&
            rule.AllowedExtensions.Any(allowed =>
                string.Equals(
                    allowed,
                    extension,
                    StringComparison.OrdinalIgnoreCase)));
    }

    public static string? Check(
        string name,
        long size,
        IReadOnlyList<MediaUploadRuleDto> rules)
    {
        if (rules.Count == 0)
        {
            return "This file cannot be checked yet because the form is not ready. Use Try again above.";
        }

        MediaUploadRuleDto? rule = FindRule(name, rules);

        if (rule is null)
        {
            return "This file type is not supported. Choose one of the file types listed above.";
        }

        if (size <= 0)
        {
            return "The selected file is empty.";
        }

        if (size > rule.MaxBytes)
        {
            return $"The file is too large. The limit for {rule.MediaType} is {rule.MaxBytes / 1048576d:0.##} MiB.";
        }

        return null;
    }
}
