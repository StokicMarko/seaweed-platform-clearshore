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

    // NotFoundException when the id does not exist.
    public Task<NewsItem> GetSingleAsync(int id) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.NewsItem reply = await client.GetSingleAsync(new Generated.NewsId { Id = id });
            return NewsMapper.ToEntity(reply);
        });

    // Replaces title, text and the whole file list. Safe to repeat.
    public Task<NewsItem> UpdateAsync(int id, NewsSubmission news) =>
        GrpcCall.RunAsync(async () =>
        {
            Generated.NewsItem reply = await client.UpdateAsync(NewsMapper.ToUpdateRequest(id, news));
            return NewsMapper.ToEntity(reply);
        });

    // Safe to repeat: the data server does not fail for an id that is already gone.
    public Task DeleteAsync(int id) =>
        GrpcCall.RunAsync(async () =>
        {
            await client.DeleteAsync(new Generated.NewsId { Id = id });
        });
}