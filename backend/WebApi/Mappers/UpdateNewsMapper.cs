using Services;
using WebApi.Requests;

namespace WebApi.Mappers;

public static class UpdateNewsMapper
{
    /// The streams are opened by the controller (one per new file, same order).
    public static UpdateNewsCommand ToCommand(UpdateNewsForm form, IReadOnlyList<Stream> streams)
    {
        AddNewsCommand add = AddNewsMapper.ToCommand(form, streams); // title, text and files are mapped once

        return new UpdateNewsCommand
        {
            Title = add.Title,
            Text = add.Text,
            KeptFiles = form.KeptFiles,
            NewFiles = add.Files
        };
    }
}