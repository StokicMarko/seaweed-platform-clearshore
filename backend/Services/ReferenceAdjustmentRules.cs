using Entities;
using RepositoryContracts;

namespace Services;

/// Reference adjustment rules shared by Submit (UC07) and the applier.
public static class ReferenceAdjustmentRules
{
    /// The reference total is one item, so it has one fixed id. This lets the open request guard allow
    /// only one open adjustment at a time.
    public const int ReferenceTotalId = 1;

    // Same limit as the database column NUMERIC(8, 2).
    private const decimal MaxKilometers = 999999.99m;

    /// ALT1: the number must be usable.
    public static void CheckNumber(decimal kilometersChanged, ValidationCollector validation)
    {
        if (kilometersChanged == 0)
        {
            validation.Add("The adjustment must not be 0.");
        }
        else if (Math.Abs(kilometersChanged) > MaxKilometers)
        {
            validation.Add($"The adjustment must be at most {MaxKilometers} km.");
        }
        else if (decimal.Round(kilometersChanged, 2) != kilometersChanged)
        {
            validation.Add("The adjustment can have at most two decimals.");
        }
    }

    /// ALT1 + ALT2. A subtraction may not bring the total below the sum of the countries.
    /// An addition cannot break that, so it is not checked.
    public static async Task CheckAsync(
        decimal kilometersChanged,
        IReferenceRepository referenceRepository,
        ICountryRepository countryRepository,
        ValidationCollector validation)
    {
        CheckNumber(kilometersChanged, validation);
        if (validation.HasErrors || kilometersChanged > 0)
        {
            return;
        }

        ReferenceTotal total = await referenceRepository.GetTotalAsync();
        List<CountryDeployment> countries = await countryRepository.GetManyAsync();
        decimal countrySum = countries.Sum(country => country.KilometersOfMesh);

        if (total.TotalKm + kilometersChanged < countrySum)
        {
            validation.Add(
                "The adjustment would make the reference total lower than the sum of the country deployments. " +
                "Incorrect country figures must be corrected through the country edit.");
        }
    }
}