using Entities;

namespace RepositoryContracts;

public interface IReferenceRepository
{
    /// Country data plus adjustments.
    Task<ReferenceTotal> GetTotalAsync();

    /// Stores the adjustment of one approved request. Safe to repeat: the same sourceRequestId gives the same adjustment.
    Task<ReferenceAdjustment> CreateAdjustmentAsync(ReferenceAdjustmentSubmission submission, int sourceRequestId);

    /// The adjustment that this request made, or null when it has not been applied.
    Task<ReferenceAdjustment?> FindAdjustmentBySourceRequestAsync(int sourceRequestId);
}