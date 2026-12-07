using Entities;

namespace GrpcRepositories;

internal static class NewsMapper
{
    // gRPC reply to entity
    public static NewsItem ToEntity(Generated.NewsItem news) => new()
    {
        Id = news.Id,
        Title = CommonMapper.ToEntity(news.Title),
        Text = CommonMapper.ToEntity(news.Text),
        Files = news.Files.Select(ToEntity).ToList(),
        PublishedAt = news.PublishedAt.ToDateTimeOffset(),
        UpdatedAt = news.UpdatedAt.ToDateTimeOffset()
    };

    // entity to gRPC request. The files are already saved, so only their names are sent.
    public static Generated.CreateNewsRequest ToCreateRequest(NewsSubmission news, int sourceRequestId)
    {
        Generated.CreateNewsRequest request = new()
        {
            Title = CommonMapper.ToProto(news.Title),
            Text = CommonMapper.ToProto(news.Text),
            SourceRequestId = sourceRequestId
        };
        request.Files.AddRange(news.Files.Select(ToProto));
        return request;
    }

    // Full replacement: title, text and the complete file list (kept + new).
    public static Generated.UpdateNewsRequest ToUpdateRequest(int id, NewsSubmission news)
    {
        Generated.UpdateNewsRequest request = new()
        {
            Id = id,
            Title = CommonMapper.ToProto(news.Title),
            Text = CommonMapper.ToProto(news.Text)
        };
        request.Files.AddRange(news.Files.Select(ToProto));
        return request;
    }

    private static MediaFile ToEntity(Generated.MediaFile file) => new(
        StoredFileName: file.StoredFileName,
        OriginalFileName: file.OriginalFileName,
        ContentType: file.ContentType);

    private static Generated.MediaFile ToProto(MediaFile file) => new()
    {
        OriginalFileName = file.OriginalFileName,
        StoredFileName = file.StoredFileName,
        ContentType = file.ContentType
    };
}