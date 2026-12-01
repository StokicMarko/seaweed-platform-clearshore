using Entities;
using Microsoft.Extensions.Options;
using Xunit;

namespace Services.Tests;

public class MediaFileValidatorTests
{
    private const long OneMb = 1024 * 1024;

    private readonly ValidationCollector _validation = new();

    // Same shape as appsettings.json.
    private static MediaFileValidator CreateValidator() => new(Options.Create(new MediaUploadOptions
    {
        Rules = new Dictionary<MediaType, MediaFileRule>
        {
            [MediaType.Image] = new() { AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"], MaxBytes = 10 * OneMb },
            [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 200 * OneMb },
            [MediaType.Model3D] = new() { AllowedExtensions = [".glb"], MaxBytes = 50 * OneMb }
        }
    }));

    [Theory]
    [InlineData("photo.jpg", MediaType.Image)]
    [InlineData("photo.jpeg", MediaType.Image)]
    [InlineData("photo.png", MediaType.Image)]
    [InlineData("photo.webp", MediaType.Image)]
    [InlineData("clip.mp4", MediaType.Video)]
    [InlineData("boom.glb", MediaType.Model3D)]
    public void Accepts_an_allowed_extension_and_returns_its_media_type(string fileName, MediaType expected)
    {
        MediaType? result = CreateValidator().Check(fileName, 1024, _validation);

        Assert.Equal(expected, result);
        Assert.False(_validation.HasErrors);
    }

    [Theory]
    [InlineData("PHOTO.JPG")]
    [InlineData("Photo.Png")]
    public void Ignores_the_case_of_the_extension(string fileName)
    {
        Assert.Equal(MediaType.Image, CreateValidator().Check(fileName, 1024, _validation));
    }

    [Fact]
    public void Uses_the_last_extension_when_the_name_has_several_dots()
    {
        Assert.Equal(MediaType.Video, CreateValidator().Check("site.visit.final.mp4", 1024, _validation));
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("doc.pdf")]
    [InlineData("clip.mov")]
    public void Rejects_an_unknown_extension_and_lists_the_allowed_ones(string fileName)
    {
        MediaType? result = CreateValidator().Check(fileName, 1024, _validation);

        Assert.Null(result);
        string message = Assert.Single(ValidationErrors.Of(_validation));
        Assert.Contains(".jpg", message);
        Assert.Contains(".mp4", message);
        Assert.Contains(".glb", message);
    }

    [Fact]
    public void Rejects_a_file_without_extension()
    {
        MediaType? result = CreateValidator().Check("README", 1024, _validation);

        Assert.Null(result);
        Assert.Contains("no extension", Assert.Single(ValidationErrors.Of(_validation)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_an_empty_file(long length)
    {
        MediaType? result = CreateValidator().Check("photo.png", length, _validation);

        Assert.Null(result);
        Assert.Equal(["The file is empty."], ValidationErrors.Of(_validation));
    }

    [Fact]
    public void Accepts_a_file_exactly_at_the_size_limit()
    {
        Assert.Equal(MediaType.Image, CreateValidator().Check("photo.png", 10 * OneMb, _validation));
        Assert.False(_validation.HasErrors);
    }

    [Fact]
    public void Rejects_a_file_one_byte_over_the_limit()
    {
        MediaType? result = CreateValidator().Check("photo.png", 10 * OneMb + 1, _validation);

        Assert.Null(result);
        Assert.Equal(["The Image file is too large. The maximum is 10 MB."], ValidationErrors.Of(_validation));
    }

    [Fact]
    public void Applies_the_size_limit_of_the_files_own_media_type()
    {
        MediaFileValidator validator = CreateValidator();

        Assert.Null(validator.Check("photo.png", 20 * OneMb, new ValidationCollector()));   // too big for an image
        Assert.Equal(MediaType.Video, validator.Check("clip.mp4", 20 * OneMb, new ValidationCollector()));
    }

    [Fact]
    public void Rejects_everything_when_no_rules_are_configured()
    {
        MediaFileValidator validator = new(Options.Create(new MediaUploadOptions()));

        Assert.Null(validator.Check("photo.png", 1024, _validation));
        Assert.True(_validation.HasErrors);
    }
}