namespace Entities;

/// The proposed data of a reference adjustment request, stored as its JSON payload.
public class ReferenceAdjustmentSubmission
{
    /// Signed: positive = add, negative = subtract. Never 0.
    public required decimal KilometersChanged { get; set; }
}