using Entities;

namespace RepositoryContracts;

public interface INewsRepository
{
    /// All published news.
    Task<List<NewsItem>> GetManyAsync();

    /// Publishes the news from one approved request.
    Task<NewsItem> CreateAsync(NewsSubmission news, int sourceRequestId); 
                                                            //records which request created the news

    /// One published news item. Throws NotFoundException when the id does not exist.
    Task<NewsItem> GetSingleAsync(int id);

    /// Replaces title, text and files of one news item (approved edit request).
    /// Same NewsSubmission as create, the id comes from the change request TargetId.
    /// Throws NotFoundException when the id does not exist.
    Task<NewsItem> UpdateAsync(int id, NewsSubmission news);

    /// Deletes one news item (approved delete request). Safe to repeat.
    Task DeleteAsync(int id);
}