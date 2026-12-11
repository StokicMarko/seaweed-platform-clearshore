using System.Net.Http.Json;
using ApiContracts.Users;

namespace Dashboard.Services.Users;

public class HttpUserReader(HttpClient http) : IUserReader
{
    public async Task<List<UserDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await http.GetFromJsonAsync<List<UserDto>>(
            "api/users",
            cancellationToken) ?? new();
    }
}
