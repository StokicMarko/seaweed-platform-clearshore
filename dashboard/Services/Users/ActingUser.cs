using ApiContracts.Users;

namespace Dashboard.Services.Users;

public class ActingUser(IUserReader userReader)
{
    public List<UserDto> Users { get; private set; } = new();
    public UserDto? Current { get; private set; }
    public bool IsMainAdmin => Current?.Role == "MainAdmin";

    public event Action? Changed;

    // The user saved in the browser, used when the list arrives after it was read.
    private int? restoredUserId;

    public async Task LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (Users.Count > 0)
        {
            return;
        }

        Users = await userReader.GetAllAsync(cancellationToken);
        Current = Users.FirstOrDefault(user => user.Id == restoredUserId) ?? Users.FirstOrDefault();
        Changed?.Invoke();
    }

    // Picks the user saved in the browser after a reload or in a new tab.
    public void Restore(int userId)
    {
        if (Users.Count == 0)
        {
            restoredUserId = userId;
            return;
        }

        SwitchTo(userId);
    }

    public string NameOf(int userId) =>
        Users.FirstOrDefault(user => user.Id == userId)?.Name ?? $"User {userId}";

    public void SwitchTo(int userId)
    {
        UserDto? user = Users.FirstOrDefault(user => user.Id == userId);

        if (user is null || user.Id == Current?.Id)
        {
            return;
        }

        Current = user;
        Changed?.Invoke();
    }
}
