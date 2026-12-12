using Entities;
using Microsoft.Extensions.Options;
using Xunit;

namespace Services.Tests;

public class ConfiguredUsersTests
{
    private readonly ConfiguredUsers _users = new(Options.Create(new CurrentUserOptions
    {
        Users =
        [
            new ConfiguredUser { Id = 1, Name = "Main Admin", Role = UserRole.MainAdmin },
            new ConfiguredUser { Id = 2, Name = "Staff One", Role = UserRole.Staff }
        ]
    }));

    [Fact]
    public void Without_a_chosen_user_the_first_configured_user_acts()
    {
        Assert.Equal(1, _users.GetActing(null).Id);
    }

    [Fact]
    public void The_role_comes_from_the_settings_not_from_the_caller()
    {
        ConfiguredUser acting = _users.GetActing(2);

        Assert.Equal(UserRole.Staff, acting.Role);
    }

    [Fact]
    public void An_unknown_user_is_refused()
    {
        Assert.Throws<NotAllowedException>(() => _users.GetActing(99));
    }
}
