using Entities;
using RepositoryContracts;

namespace GrpcRepositories;

public class NewsGrpcRepository(Generated.NewsData.NewsDataClient client) : INewsRepository
{
    public Task<List<NewsItem>> GetManyAsync() =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.NewsList reply = await client.GetManyAsync(new Google.Protobuf.WellKnownTypes.Empty());
            return reply.Items.Select(NewsMapper.ToEntity).ToList();
        });

    // Safe to repeat: the data server returns the same item for the same sourceRequestId.
    public Task<NewsItem> CreateAsync(NewsSubmission news, int sourceRequestId) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.NewsItem reply = await client.CreateAsync(NewsMapper.ToCreateRequest(news, sourceRequestId));
            return NewsMapper.ToEntity(reply);
        });
}