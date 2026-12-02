using Entities;
using Xunit;

namespace Services.Tests;

public class LocalizedTextValidatorTests
{
    private readonly ValidationCollector _validation = new();

    // ---------- Required ----------

    [Fact]
    public void Required_accepts_all_three_languages()
    {
        LocalizedTextValidator.Required("Title", new LocalizedText("Hello", "Hola", "Bonjour"), _validation);

        Assert.False(_validation.HasErrors);
    }

    [Fact]
    public void Required_rejects_missing_text_and_names_the_field()
    {
        LocalizedTextValidator.Required("Title", null, _validation);

        Assert.Equal(["Title is required in English, Spanish and French."], ValidationErrors.Of(_validation));
    }

    [Theory]
    [InlineData("", "Hola", "Bonjour")]
    [InlineData("Hello", "", "Bonjour")]
    [InlineData("Hello", "Hola", "")]
    [InlineData("Hello", "Hola", "   ")]   // spaces only counts as missing
    [InlineData("", "", "")]
    public void Required_rejects_any_missing_language(string en, string es, string fr)
    {
        LocalizedTextValidator.Required("Title", new LocalizedText(en, es, fr), _validation);

        Assert.Single(ValidationErrors.Of(_validation));
    }

    [Fact]
    public void Required_collects_errors_from_several_fields()
    {
        LocalizedTextValidator.Required("Title", null, _validation);
        LocalizedTextValidator.Required("Summary", null, _validation);

        Assert.Equal(2, ValidationErrors.Of(_validation).Count);
    }

    // ---------- OptionalAllOrNone ----------

    [Fact]
    public void OptionalAllOrNone_accepts_null()
    {
        LocalizedTextValidator.OptionalAllOrNone("Alt text", null, _validation);

        Assert.False(_validation.HasErrors);
    }

    [Theory]
    [InlineData("", "", "")]
    [InlineData("  ", " ", "\t")]
    [InlineData("Hello", "Hola", "Bonjour")]
    public void OptionalAllOrNone_accepts_none_or_all_languages(string en, string es, string fr)
    {
        LocalizedTextValidator.OptionalAllOrNone("Alt text", new LocalizedText(en, es, fr), _validation);

        Assert.False(_validation.HasErrors);
    }

    [Theory]
    [InlineData("Hello", "", "")]
    [InlineData("", "Hola", "")]
    [InlineData("", "", "Bonjour")]
    [InlineData("Hello", "Hola", "")]
    [InlineData("Hello", "", "Bonjour")]
    [InlineData("", "Hola", "Bonjour")]
    public void OptionalAllOrNone_rejects_one_or_two_languages(string en, string es, string fr)
    {
        LocalizedTextValidator.OptionalAllOrNone("Alt text", new LocalizedText(en, es, fr), _validation);

        Assert.Equal(["Alt text must be given in all three languages or left empty."], ValidationErrors.Of(_validation));
    }
}