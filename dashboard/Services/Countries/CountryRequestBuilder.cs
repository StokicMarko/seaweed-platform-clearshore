using System.Globalization;
using System.Net.Http.Headers;
using Dashboard.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace Dashboard.Services.Countries;

public static class CountryRequestBuilder
{
    public static MultipartFormDataContent Build(
        CountryFormData form,
        bool keepPhoto,
        IBrowserFile? photo,
        Stream? stream)
    {
        MultipartFormDataContent multipart = new();

        if (photo is not null && stream is not null)
        {
            StreamContent photoContent = new(stream);

            photoContent.Headers.ContentType =
                MediaTypeHeaderValue.TryParse(
                    photo.ContentType,
                    out var parsedContentType)
                    ? parsedContentType
                    : new MediaTypeHeaderValue("application/octet-stream");

            multipart.Add(photoContent, "Photo", Path.GetFileName(photo.Name));
        }

        multipart.Add(
            new StringContent(form.ParseKilometers()!.Value.ToString(CultureInfo.InvariantCulture)),
            "KilometersOfMesh");
        multipart.Add(
            new StringContent(form.ParseDevices()!.Value.ToString(CultureInfo.InvariantCulture)),
            "NumberOfDevices");

        multipart.Add(new StringContent(form.InfoEn.Trim()), "InfoEn");
        multipart.Add(new StringContent(form.InfoEs.Trim()), "InfoEs");
        multipart.Add(new StringContent(form.InfoFr.Trim()), "InfoFr");

        multipart.Add(
            new StringContent(photo is null && keepPhoto ? "true" : "false"),
            "KeepPhoto");

        return multipart;
    }
}
