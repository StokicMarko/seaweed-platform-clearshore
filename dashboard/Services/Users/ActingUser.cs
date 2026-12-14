using ApiContracts.Users;

namespace Dashboard.Services.Users;

public class ActingUser(IUserReader userReader)
{
    public List<UserDto> Users { get; private set; } = new();
    public UserDto? Current { get; private set; }
    public bool IsMainAdmin => Current?.Role == "MainAdmin";

    public event Action? Changed;

    public async Task LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (Users.Count > 0)
        {
            return;
        }

        Users = await userReader.GetAllAsync(cancellationToken);
        Current = Users.FirstOrDefault();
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
