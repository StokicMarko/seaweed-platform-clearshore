using Grpc.Core;

namespace GrpcRepositories;

/// Copies the chunks of a file that the data server streams back into a destination stream.
internal static class FileChunks
{
    public static async Task CopyToAsync(
        AsyncServerStreamingCall<Generated.FileChunk> call, Stream destination, CancellationToken cancellationToken)
    {
        await foreach (Generated.FileChunk chunk in call.ResponseStream.ReadAllAsync(cancellationToken))
        {
            await destination.WriteAsync(chunk.Data.Memory, cancellationToken);
        }
    }
}