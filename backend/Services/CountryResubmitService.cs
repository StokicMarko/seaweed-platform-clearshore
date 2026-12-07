using System.Text.Json;
using Entities;
using RepositoryContracts;

namespace Services;

/// Business rules - resubmitting a returned country request.
/// Does not run open request check (returned request is the country's open request)
public class CountryResubmitService(
    IReturnedRequestGuard returnedRequestGuard,   // my request, Returned, country target
    IMyRequestsRepository myRequestsRepository,   // saves the new payload and status (gRPC)
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator) : ICountryResubmitService
{
    public async Task<ChangeRequest> ResubmitAsync(
        int id, UpdateCountryCommand command, CancellationToken cancellationToken)
    {
        // Mine? Editable? Country request?
        ChangeRequest request = await returnedRequestGuard.GetEditableAsync(id, ChangeTarget.CountryDeployment);

        // previous
        CountryDeploymentSubmission previous = ChangeRequestPayload.Read<CountryDeploymentSubmission>(request);

        // Check the input before stored.
        ValidationCollector validation = new();
        CountrySubmissionRules.CheckNewPhoto(command, fileValidator, validation);
        CountrySubmissionRules.Check(CountrySubmissionRules.Build(command, null, null, null), validation);
        validation.ThrowIfAny();

        // Save new photo, if sent
        string? newStoredFileName = null;
        if (command.Content is not null)
        {
            newStoredFileName = await fileRepository.SaveAsync(command.Content, command.FileName!, cancellationToken);
        }

        // New file - all photo fields. 
        CountryDeploymentSubmission updated = newStoredFileName is not null
            ? CountrySubmissionRules.Build(
                command,
                newStoredFileName,
                command.FileName,
                MediaSubmissionRules.ContentTypeOrDefault(command.ContentType))
            : command.KeepPhoto
                ? CountrySubmissionRules.Build(
                    command, previous.PhotoStoredFileName, previous.PhotoOriginalFileName, previous.PhotoContentType)
                : CountrySubmissionRules.Build(command, null, null, null);

        // Save the request .NET decides status: Pending.
        ChangeRequest saved;
        try
        {
            saved = await myRequestsRepository.UpdateAsync(
                id, JsonSerializer.Serialize(updated, ChangeRequestJson.Options), ChangeStatus.Pending);
        }
        catch
        {
            // Update failed - remove new file, keep the old one.
            if (newStoredFileName is not null)
            {
                await fileRepository.TryDeleteAsync(newStoredFileName);
            }

            throw; // og error continues to the caller
        }

        // AFTER update is saved: delete the old upload if it was replaced or removed.
        //      A kept published photo is not an upload of this request, so NewPhotoOf skips it :p
        RequestFile? oldUpload = CountrySubmissionRules.NewPhotoOf(previous);
        if (oldUpload is not null && oldUpload.StoredFileName != updated.PhotoStoredFileName)
        {
            await fileRepository.TryDeleteAsync(oldUpload.StoredFileName);
        }

        return saved;
    }
}