using Entities;
using RepositoryContracts;

namespace Services;

/// Business tier of UC06 (edit a country). 
public class CountryChangeService(
    ICountryRepository countryRepository,
    IFileRepository fileRepository,
    IMediaFileValidator fileValidator,
    IOpenRequestGuard openRequestGuard,
    IChangeRequestSubmitter submitter) : ICountryChangeService
{
    public async Task EnsureCanChangeAsync(int countryId) => await LoadChangeableAsync(countryId);
    
    public async Task<ChangeRequest> SubmitUpdateAsync(
        int countryId, UpdateCountryCommand command, CancellationToken cancellationToken)
    {
        // A blocked country is refused before anything is validated or stored.
        CountryDeployment current = await LoadChangeableAsync(countryId);

        ValidationCollector validation = new();
        CountrySubmissionRules.CheckNewPhoto(command, fileValidator, validation);
        
        CountrySubmissionRules.Check(CountrySubmissionRules.Build(command, null, null, null), validation);
        validation.ThrowIfAny();

        // Only nu when everything = valid, the new photo is stored.
        string? newStoredFileName = null;
        if (command.Content is not null)
        {
            newStoredFileName = await fileRepository.SaveAsync(command.Content, command.FileName!, cancellationToken);
        }

        // New file: all three photo fields. Keep: only the current stored name. Remove: all null.
        CountryDeploymentSubmission submission = newStoredFileName is not null
            ? CountrySubmissionRules.Build(
                command,
                newStoredFileName,
                command.FileName,
                MediaSubmissionRules.ContentTypeOrDefault(command.ContentType))
            : CountrySubmissionRules.Build(command, command.KeepPhoto ? current.PhotoStoredFileName : null, null, null);

        // If saving the request fails, the submitter deletes this file again --orphan
        List<string> storedFiles = newStoredFileName is null ? [] : [newStoredFileName];

        return await submitter.SubmitAsync(
            ChangeTarget.CountryDeployment, ChangeType.Update, countryId, submission, storedFiles);
    }

    // Shared both public methods: 404 when missing, 409 when it already has an open request.
    private async Task<CountryDeployment> LoadChangeableAsync(int countryId)
    {
        CountryDeployment current = await countryRepository.GetSingleAsync(countryId);
        await openRequestGuard.EnsureNoOpenRequestAsync(ChangeTarget.CountryDeployment, countryId);
        return current;
    }
    
    public Task<List<ChangeRequest>> GetOpenRequestsAsync() =>
        openRequestGuard.GetOpenAsync(ChangeTarget.CountryDeployment);
}