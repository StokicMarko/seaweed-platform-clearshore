namespace WebApi.Controllers;

/// Closes every opened upload stream. Shared by the controllers that accept several files.
public static class StreamExtensions
{
    public static async Task DisposeAllAsync(this IEnumerable<Stream> streams)
    {
        foreach (Stream stream in streams)
        {
            await stream.DisposeAsync();
        }
    }
}