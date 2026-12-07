using Entities;
using RepositoryContracts;

namespace Services;

/// Applies approved COUNTRY change requests. ONLY class that knows country payload.
public class CountryChangeRequestApplier(
    ICountryRepository countryRepository,
    IFileRepository fileRepository) : IChangeRequestApplier
{
    public ChangeTarget TargetType => ChangeTarget.CountryDeployment;

    public async Task ApplyAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // Countries are edit only: no add, no delete.
        if (request.Type != ChangeType.Update)
        {
            throw new ValidationFailedException(["Countries can only be edited."]);
        }

        int id = RequireTargetId(request);
        CountryDeploymentSubmission submission = ChangeRequestPayload.Read<CountryDeploymentSubmission>(request);

        // The rules run again here, so a payload that was changed after submitting is not applied. :p
        ValidationCollector validation = new();
        CountrySubmissionRules.Check(submission, validation);
        validation.ThrowIfAny();

        // Read first: the old photo name is needed to delete the old file later. NotFound = 404.
        CountryDeployment current = await countryRepository.GetSingleAsync(id);

        // Data server stores exactly what it is given (full replace), so repeating call = safe.
        await countryRepository.UpdateAsync(id, submission);

        // Old photo is unused only when it was replaced or removed. On a repeat the names already match.
        if (current.PhotoStoredFileName is not null && current.PhotoStoredFileName != submission.PhotoStoredFileName)
        {
            await fileRepository.TryDeleteAsync(current.PhotoStoredFileName);
        }
    }

    // Decline: remove the photo that was uploaded for this request.
    public async Task CleanupAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        // A broken payload must not stop the admin from declining. (same as previous use cases)
        RequestFile? photo = CountrySubmissionRules.NewPhotoOf(
            ChangeRequestPayload.TryRead<CountryDeploymentSubmission>(request));
        if (photo is null)
        {
            return; // no new upload (photo kept or removed), so there is no file to delete
        }

        // Rule: never delete a file that a published country uses.
        // If the countries cannot be read, this throws and the request is kept, so nothing is deleted by mistake.
        List<CountryDeployment> published = await countryRepository.GetManyAsync();
        if (published.Any(country => country.PhotoStoredFileName == photo.StoredFileName))
        {
            return;
        }

        await fileRepository.TryDeleteAsync(photo.StoredFileName);
    }

    // True when the published country already shows this change. Then it must not be declined.
    public async Task<bool> IsAlreadyAppliedAsync(ChangeRequest request, CancellationToken cancellationToken)
    {
        CountryDeploymentSubmission? submission = ChangeRequestPayload.TryRead<CountryDeploymentSubmission>(request);
        if (submission is null || request.TargetId is null)
        {
            return false;
        }

        List<CountryDeployment> published = await countryRepository.GetManyAsync();
        CountryDeployment? current = published.FirstOrDefault(country => country.Id == request.TargetId);

        return current is not null
               && current.KilometersOfMesh == submission.KilometersOfMesh
               && current.NumberOfDevices == submission.NumberOfDevices
               && current.PhotoStoredFileName == submission.PhotoStoredFileName
               && current.Info == submission.Info;
    }

    // Admin preview: the new photo of this request (an empty list when the photo was kept or removed).
    public IReadOnlyList<RequestFile> GetFiles(ChangeRequest request)
    {
        RequestFile? photo = CountrySubmissionRules.NewPhotoOf(
            ChangeRequestPayload.TryRead<CountryDeploymentSubmission>(request));
        return photo is null ? [] : [photo];
    }

    private static int RequireTargetId(ChangeRequest request) =>
        request.TargetId ?? throw new ValidationFailedException(["The change request has no target id."]);
}