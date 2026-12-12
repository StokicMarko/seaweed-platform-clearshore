using Entities;

namespace Services;

public interface ICurrentUser
{
    int Id { get; }
    UserRole Role { get; }
}
