using Entities;

namespace GrpcRepositories;

// Only converts. No calls, no rules.
internal static class ReferenceMapper
{
    public static ReferenceTotal ToEntity(Generated.ReferenceTotal total) => new()
    {
        TotalKm = decimal.Round((decimal)total.TotalKm, 2),
        YearsOfExperience = total.YearsOfExperience
    };

    public static ReferenceAdjustment ToEntity(Generated.ReferenceAdjustment adjustment) => new()
    {
        Id = adjustment.Id,
        KilometersChanged = decimal.Round((decimal)adjustment.KilometersChanged, 2),
        PublishedAt = adjustment.PublishedAt.ToDateTimeOffset()
    };

    public static Generated.CreateReferenceAdjustmentRequest ToCreateRequest(
        ReferenceAdjustmentSubmission submission, int sourceRequestId) => new()
    {
        KilometersChanged = (double)submission.KilometersChanged,
        SourceRequestId = sourceRequestId
    };
}