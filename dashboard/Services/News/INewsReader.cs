using ApiContracts.News;

namespace Dashboard.Services.News;

public interface INewsReader
{
    Task<NewsDto> GetSingleAsync(
        int id,
        CancellationToken cancellationToken = default);

    string GetFileUrl(NewsFileDto file);
}