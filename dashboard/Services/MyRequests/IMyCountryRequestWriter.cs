using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.MyRequests;

public interface IMyCountryRequestWriter
{
    Task<MediaSubmissionResult> ResubmitCountryAsync(
        int id,
        CountryFormData form,
        bool keepPhoto,
        IBrowserFile? photo,
        long maximumFileBytes,
        CancellationToken cancellationToken = default);
}
