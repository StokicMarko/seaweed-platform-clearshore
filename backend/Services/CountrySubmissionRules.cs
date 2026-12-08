using Entities;

namespace Services;

/// Country rules shared by Submit (UC06) and the applier, so each rule is written once.
public static class CountrySubmissionRules
{
    // Same limit as the database column NUMERIC(8, 2).
    private const decimal MaxKilometers = 999999.99m;

    public static void Check(CountryDeploymentSubmission submission, ValidationCollector validation)
    {
        if (submission.KilometersOfMesh < 0 || submission.KilometersOfMesh > MaxKilometers)
        {
            validation.Add($"Kilometers of mesh must be between 0 and {MaxKilometers}.");
        }
        else if (decimal.Round(submission.KilometersOfMesh, 2) != submission.KilometersOfMesh)
        {
            validation.Add("Kilometers of mesh can have at most two decimals.");
        }

        if (submission.NumberOfDevices < 0)
        {
            validation.Add("Number of devices must be 0 or more.");
        }

        // The info text is optional: all three languages or none.
        LocalizedTextValidator.OptionalAllOrNone("Info text", submission.Info, validation);
    }

    /// The photo of a NEW upload (stored name, original name and content type all set), or null.
    /// A kept photo has only the stored name, so it is null here: it is already published.
    /// Used by the preview and by decline: only a new upload may be shown or deleted.
    public static RequestFile? NewPhotoOf(CountryDeploymentSubmission? submission) =>
        submission is not null &&
        !string.IsNullOrWhiteSpace(submission.PhotoStoredFileName) &&
        !string.IsNullOrWhiteSpace(submission.PhotoOriginalFileName) &&
        !string.IsNullOrWhiteSpace(submission.PhotoContentType)
            ? new RequestFile(
                submission.PhotoStoredFileName,
                submission.PhotoOriginalFileName,
                submission.PhotoContentType)
            : null;
    
    /// Edit and Resubmit: a new photo must be an allowed file and an image. No file = nothing to check.
    public static void CheckNewPhoto(
        UpdateCountryCommand command, IMediaFileValidator fileValidator, ValidationCollector validation)
    {
        if (command.Content is null)
        {
            return;
        }

        MediaType? type = fileValidator.Check(command.FileName ?? "", command.Length, validation);
        if (type is not null && type != MediaType.Image)
        {
            validation.Add("The photo must be an image.");
        }
    }

    /// Edit and Resubmit: turns form input into the payload (saved inside the change request.)
    // photo values chosen by the caller (new, kept,  none).
    public static CountryDeploymentSubmission Build(
        UpdateCountryCommand command, string? storedFileName, string? originalFileName, string? contentType) =>
        new()
        {
            KilometersOfMesh = command.KilometersOfMesh,
            NumberOfDevices = command.NumberOfDevices,
            Info = command.Info!,
            PhotoStoredFileName = storedFileName,
            PhotoOriginalFileName = originalFileName,
            PhotoContentType = contentType
        };
}