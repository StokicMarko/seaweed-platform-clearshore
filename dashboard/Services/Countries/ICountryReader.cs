using ApiContracts.Country;

namespace Dashboard.Services.Countries;

public interface ICountryReader
{
    Task<List<CountryDto>> GetManyAsync(
        CancellationToken cancellationToken = default);

    Task<CountryDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default);

    string? GetPhotoUrl(CountryDto country);
}
