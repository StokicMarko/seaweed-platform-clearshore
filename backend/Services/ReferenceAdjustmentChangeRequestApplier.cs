using Entities;
using RepositoryContracts;

namespace Services;

/// Applies approved REFERENCE_ADJUSTMENT change requests. ONLY class that knows the adjustment payload.
/// The total is a view, so approving only adds one adjustment row: the total updates itself (staff never update it twice).
public class ReferenceAdjustmentChangeRequestApplier(
    IReferenceRepository referenceRepository,
    ICountryRepository countryRepository) : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.ReferenceAdjustment;

    public async Task ApplyAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // Adjustments are only added, never edited or deleted.
        if (request.Type != ChangeType.Create)
        {
            throw new ValidationFailedException(["Reference adjustments can only be added."]);
        }

        ReferenceAdjustmentSubmission submission = ChangeRequestPayload.Read<ReferenceAdjustmentSubmission>(request);

        // Safe to repeat. Checked BEFORE the rules: the total already includes this adjustment,
        // so the "not below the countries" rule would wrongly refuse the second approval.
        if (await referenceRepository.FindAdjustmentBySourceRequestAsync(request.Id) is not null)
        {
            return;
        }

        // The rules run again here: a country may have grown since the request was submitted.
        ValidationCollector validation = new();
        await ReferenceAdjustmentRules.CheckAsync(
            submission.KilometersChanged, referenceRepository, countryRepository, validation);
        validation.ThrowIfAny();

        await referenceRepository.CreateAdjustmentAsync(submission, request.Id);
    }

    // No files are stored for an adjustment, so decline has nothing to delete.
    public Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken) => Task.CompletedTask;

    // True when the adjustment of this request already exists. Then it must not be declined or returned.
    public async Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken) =>
        await referenceRepository.FindAdjustmentBySourceRequestAsync(request.Id) is not null;

    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request) => [];
}