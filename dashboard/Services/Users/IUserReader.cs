using ApiContracts.Users;

namespace Dashboard.Services.Users;

public interface IUserReader
{
    Task<List<UserDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
