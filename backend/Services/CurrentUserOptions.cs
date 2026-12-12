namespace Services;

public class CurrentUserOptions
{
    public const string SectionName = "CurrentUser";

    public List<ConfiguredUser> Users { get; set; } = [];
}
