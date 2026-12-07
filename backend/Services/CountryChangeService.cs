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

        // The photo must be an image.
        if (command.Content is not null)
        {
            MediaType? type = fileValidator.Check(command.FileName ?? "", command.Length, validation);
            if (type is not null && type != MediaType.Image)
            {
                validation.Add("The photo must be an image.");
            }
        }
        
        CountrySubmissionRules.Check(BuildSubmission(command, null, null, null), validation);
        validation.ThrowIfAny();

        // the new photo is stored.
        string? newStoredFileName = null;
        if (command.Content is not null)
        {
            newStoredFileName = await fileRepository.SaveAsync(command.Content, command.FileName!, cancellationToken);
        }

        // New file: all three photo fields. Keep: only the current stored name. Remove: all null.
        CountryDeploymentSubmission submission = newStoredFileName is not null
            ? BuildSubmission(
                command,
                newStoredFileName,
                command.FileName,
                MediaSubmissionRules.ContentTypeOrDefault(command.ContentType))
            : BuildSubmission(command, command.KeepPhoto ? current.PhotoStoredFileName : null, null, null);

        // If saving the request fails, the submitter deletes file (again) -- no orphans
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

    // Form input into payload (chnage req)
    private static CountryDeploymentSubmission BuildSubmission(
        UpdateCountryCommand command, string? storedFileName, string? originalFileName, string? contentType) =>
        new()
        {
            KilometersOfMesh = command.KilometersOfMesh,
            NumberOfDevices = command.NumberOfDevices,
            Info = command.Info!, //copies how Media does Title!. It may need a change if your submission's Info has a different type.
            PhotoStoredFileName = storedFileName,
            PhotoOriginalFileName = originalFileName,
            PhotoContentType = contentType
        };
    
    public Task<List<ChangeRequest>> GetOpenRequestsAsync() =>
        openRequestGuard.GetOpenAsync(ChangeTarget.CountryDeployment);
}