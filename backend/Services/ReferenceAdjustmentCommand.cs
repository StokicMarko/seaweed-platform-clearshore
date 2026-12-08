namespace Services;

/// The raw input of the adjust form (UC07). Kilometers is what staff typed, so it must be above 0;
/// the direction decides the sign of the change.
public class ReferenceAdjustmentCommand
{
    public AdjustmentDirection Direction { get; set; }
    public decimal Kilometers { get; set; }
}