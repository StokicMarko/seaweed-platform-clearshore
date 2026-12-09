namespace ApiContracts.Reference;

/// The proposed adjustment stored in a change request.
/// Positive adds kilometers; negative subtracts kilometers.
public class ReferenceAdjustmentPayloadDto
{
    public required decimal KilometersChanged { get; set; }
}