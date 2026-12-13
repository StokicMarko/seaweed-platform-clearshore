using System.Globalization;
using ApiContracts.Media;

namespace Dashboard.Models;

public class CountryFormData
{
    private const decimal MaxKilometers = 999999.99m;

    public string KilometersOfMesh { get; set; } = "0";
    public string NumberOfDevices { get; set; } = "0";

    public string InfoEn { get; set; } = "";
    public string InfoEs { get; set; } = "";
    public string InfoFr { get; set; } = "";

    public static List<MediaUploadRuleDto> PhotoRules(IEnumerable<MediaUploadRuleDto> rules)
    {
        return rules
            .Where(rule =>
                rule.MediaType == "Image" &&
                rule.MaxBytes > 0 &&
                rule.AllowedExtensions.Count > 0)
            .ToList();
    }

    public decimal? ParseKilometers()
    {
        return decimal.TryParse(
            KilometersOfMesh.Trim(),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out decimal value)
            ? value
            : null;
    }

    public int? ParseDevices()
    {
        return int.TryParse(
            NumberOfDevices.Trim(),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out int value)
            ? value
            : null;
    }

    public CountryFormData Copy()
    {
        return new CountryFormData
        {
            KilometersOfMesh = KilometersOfMesh,
            NumberOfDevices = NumberOfDevices,
            InfoEn = InfoEn,
            InfoEs = InfoEs,
            InfoFr = InfoFr
        };
    }

    public bool IsSameAs(CountryFormData other)
    {
        bool sameKilometers = ParseKilometers() is decimal kilometers &&
                              other.ParseKilometers() is decimal otherKilometers
            ? kilometers == otherKilometers
            : FormText.Same(KilometersOfMesh, other.KilometersOfMesh);

        bool sameDevices = ParseDevices() is int devices &&
                           other.ParseDevices() is int otherDevices
            ? devices == otherDevices
            : FormText.Same(NumberOfDevices, other.NumberOfDevices);

        return sameKilometers &&
               sameDevices &&
               FormText.Same(InfoEn, other.InfoEn) &&
               FormText.Same(InfoEs, other.InfoEs) &&
               FormText.Same(InfoFr, other.InfoFr);
    }

    public Dictionary<string, string> Validate(
        (string Name, long Size)? photo,
        IReadOnlyList<MediaUploadRuleDto> rules)
    {
        Dictionary<string, string> errors = new();

        if (photo is (string name, long size))
        {
            string? photoError = UploadFileCheck.Check(name, size, rules);

            if (photoError is not null)
            {
                errors["photo"] = photoError;
            }
        }

        decimal? kilometers = ParseKilometers();

        if (kilometers is null || kilometers > MaxKilometers)
        {
            errors["kilometers"] = $"Enter a number from 0 to {MaxKilometers.ToString(CultureInfo.InvariantCulture)}.";
        }
        else if (decimal.Round(kilometers.Value, 2) != kilometers.Value)
        {
            errors["kilometers"] = "Use at most two decimals.";
        }

        if (ParseDevices() is null)
        {
            errors["devices"] = "Enter a whole number, 0 or more.";
        }

        CheckInfo(errors);

        return errors;
    }

    private void CheckInfo(Dictionary<string, string> errors)
    {
        (string Code, string Language, string Value)[] texts =
        [
            ("en", "English", InfoEn),
            ("es", "Spanish", InfoEs),
            ("fr", "French", InfoFr)
        ];

        if (texts.All(text => string.IsNullOrWhiteSpace(text.Value)))
        {
            return;
        }

        foreach ((string code, string language, string value) in texts)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                errors[$"info-{code}"] =
                    $"Enter the {language} info text, or leave the info text empty in all three languages.";
            }
        }
    }
}
