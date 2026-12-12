namespace Services;

public interface IConfiguredUsers
{
    List<ConfiguredUser> GetAll();

    ConfiguredUser GetActing(int? requestedId);
}
