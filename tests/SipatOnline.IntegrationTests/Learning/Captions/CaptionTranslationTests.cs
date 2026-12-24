using SipatOnline.Learning.Application;
using SipatOnline.Learning.Infrastructure.Captions;

namespace SipatOnline.IntegrationTests.Learning.Captions;

/// <summary>What is asked of the model that translates the subtitles, how its answer is read, and the languages it is asked for.</summary>
public sealed class CaptionTranslationTests
{
    [Fact]
    public void The_answer_of_the_model_is_read_by_its_numbers()
    {
        var read = TranslationFormat.Read("Here you go:\n2| dos\n1| uno\n 3 | tres | y más\n", 3);

        Assert.Equal(["uno", "dos", "tres | y más"], read);
    }

    [Theory]
    [InlineData("1| uno\n3| tres")]
    [InlineData("1| uno\n2|   \n3| tres")]
    [InlineData("")]
    public void An_incomplete_answer_is_refused(string reply)
    {
        Assert.Throws<WorkFailedException>(() => TranslationFormat.Read(reply, 3));
    }

    [Fact]
    public void Only_the_languages_we_translate_to_are_configured()
    {
        Assert.Equal(["es", "libras"], new VideoCaptionOptions().Languages);
        Assert.Equal(["es", "en"], new VideoCaptionOptions { TranslateTo = " es, en ,fr,es" }.Languages);
        Assert.Empty(new VideoCaptionOptions { TranslateTo = "" }.Languages);
    }
}
