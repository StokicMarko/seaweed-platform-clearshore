using Entities;
using Services;
using WebApi.Requests;

namespace WebApi.Mappers;

public static class UpdateCountryMapper
{
    public static UpdateCountryCommand ToCommand(UpdateCountryForm form, Stream? content) => new()
    {
        KilometersOfMesh = form.KilometersOfMesh,
        NumberOfDevices = form.NumberOfDevices,
        Info = new LocalizedText(form.InfoEn ?? "", form.InfoEs ?? "", form.InfoFr ?? ""),
        KeepPhoto = form.KeepPhoto,
        Content = content, //the opened stream of form.Photo, or null when no photo was sent.
        FileName = form.Photo?.FileName,
        Length = form.Photo?.Length ?? 0,
        ContentType = form.Photo?.ContentType
    };
}