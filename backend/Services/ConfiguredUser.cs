using Entities;

namespace Services;

public class ConfiguredUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public UserRole Role { get; set; }
}
