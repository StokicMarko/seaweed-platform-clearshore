using Entities;
using Services;

namespace WebApi.Users;

public class HeaderCurrentUser(IHttpContextAccessor httpContextAccessor, IConfiguredUsers configuredUsers)
    : ICurrentUser
{
    public const string HeaderName = "X-User-Id";

    private ConfiguredUser? acting;

    public int Id => Acting.Id;
    public UserRole Role => Acting.Role;

    private ConfiguredUser Acting => acting ??= configuredUsers.GetActing(ReadRequestedId());

    private int? ReadRequestedId()
    {
        string? value = httpContextAccessor.HttpContext?.Request.Headers[HeaderName];

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return int.TryParse(value, out int id)
            ? id
            : throw new NotAllowedException($"The {HeaderName} header must be a user id.");
    }
}
