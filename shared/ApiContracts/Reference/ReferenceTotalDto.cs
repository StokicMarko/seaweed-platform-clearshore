namespace ApiContracts.Reference;

/// The reference total shown on the totals page: country data plus all adjustments.
public class ReferenceTotalDto
{
    public decimal TotalKm { get; set; }
    public int YearsOfExperience { get; set; }
}