using Entities;
using RepositoryContracts;

namespace Services;

/// Media rules shared by Add (UC03), Edit (UC04) and Resubmit (UC08).
///  Text and technology checks shared by Add, Edit and Resubmit. The file check stays in each service.
public static class MediaSubmissionRules
{
    /// At least one technology, and every type must exist.
    public static async Task CheckTechnologiesAsync(
        ITechnologyRepository technologyRepository, List<string> types, ValidationCollector validation)
    {
        if (types.Count == 0)
        {
            validation.Add("Choose at least one technology.");
            return;
        }

        List<Technology> technologies = await technologyRepository.GetManyAsync();
        HashSet<string> known = technologies.Select(technology => technology.Type).ToHashSet();

        foreach (string type in types.Where(type => !known.Contains(type)).Distinct())
        {
            validation.Add($"Unknown technology '{type}'.");
        }
    }
    
    // Problems are collected, so the user gets all of them at once.
    public static async Task CheckFieldsAsync(
        ITechnologyRepository technologyRepository,
        LocalizedText? title,
        LocalizedText? description,
        List<string> technologyTypes,
        ValidationCollector validation)
    {
        LocalizedTextValidator.Required("Title", title, validation);
        LocalizedTextValidator.OptionalAllOrNone("Description", description, validation);
        await CheckTechnologiesAsync(technologyRepository, technologyTypes, validation);
    }

    // If the browser sends no file type, use the general type for any file.
    public static string ContentTypeOrDefault(string? contentType) =>
        string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;
    
    /// Three empty texts mean "no description".
    public static LocalizedText? NullIfEmpty(LocalizedText? description) =>
        description is null ||
        (string.IsNullOrWhiteSpace(description.En) &&
         string.IsNullOrWhiteSpace(description.Es) &&
         string.IsNullOrWhiteSpace(description.Fr))
            ? null
            : description;
}