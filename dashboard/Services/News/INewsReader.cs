using ApiContracts.News;

namespace Dashboard.Services.News;

public interface INewsReader
{
    Task<List<NewsDto>> GetManyAsync(
        CancellationToken cancellationToken = default);

    Task<NewsDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default);

    string GetFileUrl(NewsFileDto file);
}
