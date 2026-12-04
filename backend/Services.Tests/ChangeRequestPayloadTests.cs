using System.Text.Json;
using Entities;
using Xunit;

namespace Services.Tests;

public class ChangeRequestPayloadTests
{
    private static ChangeRequest Request(string? payloadJson) => new() { Id = 1, PayloadJson = payloadJson };

    private static string ValidPayload() => JsonSerializer.Serialize(
        new NewsSubmission
        {
            Title = new LocalizedText("t en", "t es", "t fr"),
            Text = new LocalizedText("b en", "b es", "b fr"),
            Files = [new MediaFile("stored.png", "original.png", "image/png")]
        },
        ChangeRequestJson.Options);

    [Fact]
    public void Reads_a_payload_written_with_the_shared_json_settings()
    {
        NewsSubmission submission = ChangeRequestPayload.Read<NewsSubmission>(Request(ValidPayload()));

        Assert.Equal(new LocalizedText("t en", "t es", "t fr"), submission.Title);
        Assert.Equal(new MediaFile("stored.png", "original.png", "image/png"), Assert.Single(submission.Files));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public void Read_refuses_a_broken_payload(string? broken)
    {
        Assert.Throws<ValidationFailedException>(() => ChangeRequestPayload.Read<NewsSubmission>(Request(broken)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ this is not json")]
    [InlineData("null")]
    public void TryRead_gives_null_for_a_broken_payload(string? broken)
    {
        Assert.Null(ChangeRequestPayload.TryRead<NewsSubmission>(Request(broken)));
    }

    [Fact]
    public void TryRead_gives_the_payload_when_it_is_valid()
    {
        Assert.NotNull(ChangeRequestPayload.TryRead<NewsSubmission>(Request(ValidPayload())));
    }
}