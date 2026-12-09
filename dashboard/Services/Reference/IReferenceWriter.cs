using Dashboard.Services.Media;

namespace Dashboard.Services.Reference;

public interface IReferenceWriter
{
    /// Proposes an adjustment. direction is ReferenceAdjustmentRequestDto.Add or .Subtract.
    Task<MediaSubmissionResult> SubmitAdjustmentAsync(
        string direction, decimal kilometers, CancellationToken cancellationToken = default);
}