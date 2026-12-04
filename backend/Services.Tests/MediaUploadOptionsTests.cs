using Entities;
using Xunit;

namespace Services.Tests;

public class MediaUploadOptionsTests
{
    private const long OneMb = 1024 * 1024;

    private static MediaUploadOptions Options(int maxFilesPerNews) => new()
    {
        MaxFilesPerNews = maxFilesPerNews,
        Rules = new Dictionary<MediaType, MediaFileRule>
        {
            [MediaType.Image] = new() { AllowedExtensions = [".png"], MaxBytes = 10 * OneMb },
            [MediaType.Video] = new() { AllowedExtensions = [".mp4"], MaxBytes = 200 * OneMb }
        }
    };

    [Fact]
    public void The_server_limit_fits_one_file_of_the_largest_size_and_the_text_fields()
    {
        Assert.Equal(200 * OneMb + OneMb, Options(5).SingleFileRequestBytes);
    }

    [Fact]
    public void The_news_limit_fits_the_most_files_of_the_largest_size_and_the_text_fields()
    {
        Assert.Equal(5 * 200 * OneMb + OneMb, Options(5).LargestRequestBytes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_news_limit_always_fits_at_least_one_file(int maxFilesPerNews)
    {
        Assert.Equal(200 * OneMb + OneMb, Options(maxFilesPerNews).LargestRequestBytes);
    }
}