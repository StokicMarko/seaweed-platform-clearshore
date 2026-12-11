using Microsoft.Extensions.Options;

namespace Services;

public class ConfiguredUsers(IOptions<CurrentUserOptions> options) : IConfiguredUsers
{
    public List<ConfiguredUser> GetAll() => options.Value.Users.ToList();

    public ConfiguredUser GetActing(int? requestedId)
    {
        List<ConfiguredUser> users = options.Value.Users;

        if (users.Count == 0)
        {
            throw new InvalidOperationException("No users are configured in the CurrentUser section.");
        }

        if (requestedId is null)
        {
            return users[0];
        }

        return users.FirstOrDefault(user => user.Id == requestedId)
               ?? throw new NotAllowedException($"User {requestedId} is not a configured user.");
    }
}
