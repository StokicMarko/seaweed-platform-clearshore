using Entities;
using Services;
using WebApi.Requests;

namespace WebApi.Mappers;

public static class AddNewsMapper
{
    /// The streams are opened by the controller (one per file, same order), so the controller decides when they close.
    public static AddNewsCommand ToCommand(AddNewsForm form, IReadOnlyList<Stream> streams) => new()
    {
        Title = new LocalizedText(form.TitleEn ?? "", form.TitleEs ?? "", form.TitleFr ?? ""),
        Text = new LocalizedText(form.TextEn ?? "", form.TextEs ?? "", form.TextFr ?? ""),
        Files = form.Files.Select((file, index) => new NewsUploadFile
        {
            Content = streams[index],
            FileName = file.FileName,
            Length = file.Length,
            ContentType = file.ContentType
        }).ToList()
    };
}