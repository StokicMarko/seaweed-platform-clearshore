using ApiContracts.Media;
using Entities;
using Microsoft.Extensions.Options;
using WebApi.Controllers;
using Xunit;

namespace Services.Tests;

public class MediaUploadControllerTests
{
    private static List<MediaUploadRuleDto> GetRules(MediaUploadOptions options)
    {
        MediaUploadController controller = new(Options.Create(options));
        return Assert.IsType<List<MediaUploadRuleDto>>(controller.GetRules().Value);
    }

    [Fact]
    public void Returns_one_rule_per_configured_media_type()
    {
        List<MediaUploadRuleDto> rules = GetRules(new MediaUploadOptions
        {
            Rules = new Dictionary<MediaType, MediaFileRule>
            {
                [MediaType.Image] = new() { AllowedExtensions = [".jpg", ".png"], MaxBytes = 10_485_760 },
                [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 209_715_200 }
            }
        });

        Assert.Equal(2, rules.Count);

        MediaUploadRuleDto image = Assert.Single(rules, rule => rule.MediaType == "Image");
        Assert.Equal([".jpg", ".png"], image.AllowedExtensions);
        Assert.Equal(10_485_760, image.MaxBytes);

        MediaUploadRuleDto video = Assert.Single(rules, rule => rule.MediaType == "Video");
        Assert.Equal([".mp4"], video.AllowedExtensions);
        Assert.Equal(209_715_200, video.MaxBytes);
    }

    [Fact]
    public void Returns_the_media_type_as_its_name()
    {
        List<MediaUploadRuleDto> rules = GetRules(new MediaUploadOptions
        {
            Rules = new Dictionary<MediaType, MediaFileRule>
            {
                [MediaType.Model3D] = new() { AllowedExtensions = [".glb"], MaxBytes = 1 }
            }
        });

        Assert.Equal("Model3D", Assert.Single(rules).MediaType);
    }

    [Fact]
    public void Returns_an_empty_list_when_no_rules_are_configured()
    {
        Assert.Empty(GetRules(new MediaUploadOptions()));
    }
}