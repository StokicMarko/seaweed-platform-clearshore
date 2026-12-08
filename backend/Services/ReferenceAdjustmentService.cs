using Entities;
using RepositoryContracts;

namespace Services;

/// Business tier of UC07.
public class ReferenceAdjustmentService(
    IReferenceRepository referenceRepository,
    ICountryRepository countryRepository,
    IOpenRequestGuard openRequestGuard,
    IChangeRequestSubmitter submitter) : IReferenceAdjustmentService
{
    public Task<ReferenceTotal> GetTotalAsync() => referenceRepository.GetTotalAsync();

    public Task EnsureCanChangeAsync() =>
        openRequestGuard.EnsureNoOpenRequestAsync(
            ChangeTarget.ReferenceAdjustment, ReferenceAdjustmentRules.ReferenceTotalId);

    public async Task<ChangeRequest> SubmitAsync(
        ReferenceAdjustmentCommand command, CancellationToken cancellationToken)
    {
        // A blocked total is refused before anything is validated.
        await EnsureCanChangeAsync();

        // ALT1: staff type a plain number above 0; the direction gives the sign.
        if (command.Kilometers <= 0)
        {
            throw new ValidationFailedException(["Enter a number greater than 0."]);
        }

        decimal kilometersChanged = command.Direction == AdjustmentDirection.Subtract
            ? -command.Kilometers
            : command.Kilometers;

        // ALT1 + ALT2 (the same rules run again when the Main Admin approves).
        ValidationCollector validation = new();
        await ReferenceAdjustmentRules.CheckAsync(kilometersChanged, referenceRepository, countryRepository, validation);
        validation.ThrowIfAny();

        ReferenceAdjustmentSubmission submission = new() { KilometersChanged = kilometersChanged };

        // No files belong to this request.
        return await submitter.SubmitAsync(
            ChangeTarget.ReferenceAdjustment,
            ChangeType.Create,
            ReferenceAdjustmentRules.ReferenceTotalId,
            submission,
            []);
    }
}