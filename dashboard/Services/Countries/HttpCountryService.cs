using System.Net.Http.Json;
using ApiContracts.Country;
using Dashboard.Models;
using Dashboard.Services.Media;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.Countries;

public class HttpCountryService(HttpClient http) : ICountryReader, ICountryWriter
{
    public async Task<List<CountryDto>> GetManyAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            "api/countries",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The country list could not be loaded. Please try again.",
            cancellationToken);

        List<CountryDto>? countries = await response.Content
            .ReadFromJsonAsync<List<CountryDto>>(
                cancellationToken: cancellationToken);

        return countries ?? throw new InvalidOperationException(
            "The server returned an empty country list.");
    }

    public async Task<CountryDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await http.GetAsync(
            $"api/countries/{id}",
            cancellationToken);

        await HttpResponseChecks.EnsureSuccessAsync(
            response,
            "The country could not be loaded. Please try again.",
            cancellationToken);

        CountryDto? country = await response.Content
            .ReadFromJsonAsync<CountryDto>(
                cancellationToken: cancellationToken);

        return country ?? throw new InvalidOperationException(
            "The server returned an empty country response.");
    }

    public string? GetPhotoUrl(CountryDto country)
    {
        return country.PhotoUrl is null
            ? null
            : new Uri(http.BaseAddress!, country.PhotoUrl).ToString();
    }

    public async Task<MediaSubmissionResult> UpdateCountryAsync(
        int id,
        CountryFormData form,
        bool keepPhoto,
        IBrowserFile? photo,
        long maximumFileBytes,
        CancellationToken cancellationToken = default)
    {
        await using Stream? stream = photo?.OpenReadStream(
            maximumFileBytes,
            cancellationToken);

        using MultipartFormDataContent multipart =
            CountryRequestBuilder.Build(form, keepPhoto, photo, stream);

        using HttpResponseMessage response = await http.PutAsync(
            $"api/countries/{id}",
            multipart,
            cancellationToken);

        return await SubmissionResponseReader.ReadAsync(
            response,
            cancellationToken);
    }
}
