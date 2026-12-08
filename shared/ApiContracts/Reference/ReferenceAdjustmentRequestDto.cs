namespace ApiContracts.Reference;

/// What the adjust form sends. Kilometers is the plain number staff typed (above 0);
/// Direction decides the sign. Sent as text so the dashboard does not need the Services enum.
public class ReferenceAdjustmentRequestDto
{
    public const string Add = "Add";
    public const string Subtract = "Subtract";

    public required string Direction { get; set; }
    public decimal Kilometers { get; set; }
}