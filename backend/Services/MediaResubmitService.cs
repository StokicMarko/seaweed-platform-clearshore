using System.Text.Json;
using Entities;
using RepositoryContracts;

namespace Services;

// Business rules: Resubmitting a returned media request.
// It does not run the open request check: the returned request itself is the item's open request, so it would block its own resubmit.
public class MediaResubmitService(
    IMyRequestsService myRequestsService,            
    IMyRequestsRepository myRequestsRepository,      // saves the update (gRPC)
    ITechnologyRepository technologyRepository,
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator) : IMediaResubmitService
{
    public async Task<ChangeRequest> ResubmitAsync(
        int id, UpdateMediaCommand command, CancellationToken cancellationToken)
    {
        // Is it my request, and may it be edited? :P
        ChangeRequest request = await myRequestsService.GetSingleAsync(id);
        RequireReturnedMedia(request);

        // The data proposed last time. (if the file is kept)
        MediaSubmission previous = MediaChangeRequestApplier.ReadPayload(request);

        //  Check inputs before anything is stored.
        ValidationCollector validation = new();

        MediaType? newMediaType = null;
        if (command.Content is not null)
        {
            newMediaType = fileValidator.Check(command.FileName ?? "", command.Length, validation);
        }

        await MediaSubmissionRules.CheckFieldsAsync(
            technologyRepository, command.Title, command.Description, command.TechnologyTypes, validation);

        validation.ThrowIfAny();

        // Save the new file, only if one was sent.
        string? newFile = null;
        if (command.Content is not null)
        {
            newFile = await fileRepository.SaveAsync(command.Content, command.FileName!, cancellationToken);
        }

        // No new file: copy the previous file information. No new file = null
        MediaSubmission updated = new()
        {
            TechnologyTypes = command.TechnologyTypes.Distinct().ToList(),
            Title = command.Title!, 
            Description = MediaSubmissionRules.NullIfEmpty(command.Description),
            MediaType = newFile is null ? previous.MediaType : newMediaType,
            StoredFileName = newFile ?? previous.StoredFileName,
            OriginalFileName = newFile is null ? previous.OriginalFileName : command.FileName,
            ContentType = newFile is null
                ? previous.ContentType
                : MediaSubmissionRules.ContentTypeOrDefault(command.ContentType)
        };

        // Save the request. .NET decides the new status: Pending.
        ChangeRequest saved;
        try
        {
            saved = await myRequestsRepository.UpdateAsync(
                id, JsonSerializer.Serialize(updated, ChangeRequestJson.Options), ChangeStatus.Pending);
        }
        catch
        {
            // The update failed: remove the new file and keep the old one.
            if (newFile is not null)
            {
                await fileRepository.TryDeleteAsync(newFile);
            }

            throw; // the original error continues to the caller
        }

        //  AFTERrr update is saved: delete the file that was replaced.
        if (newFile is not null && previous.StoredFileName is not null)
        {
            await fileRepository.TryDeleteAsync(previous.StoredFileName);
        }

        return saved;
    }

    private static void RequireReturnedMedia(ChangeRequest request)
    {
        if (request.Status != ChangeStatus.Returned)
        {
            throw new ValidationFailedException(["Only a returned request can be edited."]);
        }

        if (request.Type == ChangeType.Delete)
        {
            throw new ValidationFailedException(["A delete request has nothing to edit."]);
        }

        if (request.TargetType != ChangeTarget.Media)
        {
            throw new ValidationFailedException(["Only a media request can be edited here."]);
        }
    }
}