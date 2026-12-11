namespace Dashboard.Services.Users;

public class ActingUserHandler(CircuitServicesAccessor servicesAccessor) : DelegatingHandler
{
    public const string HeaderName = "X-User-Id";

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ActingUser? actingUser = servicesAccessor.Services?.GetService<ActingUser>();

        if (actingUser?.Current is not null)
        {
            request.Headers.Remove(HeaderName);
            request.Headers.Add(HeaderName, actingUser.Current.Id.ToString());
        }

        return base.SendAsync(request, cancellationToken);
    }
}
