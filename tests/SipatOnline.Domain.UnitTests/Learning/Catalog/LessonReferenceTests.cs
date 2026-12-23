using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

public sealed class LessonReferenceTests
{
    private static readonly Guid Video = Guid.NewGuid();

    [Fact]
    public void A_video_of_the_library_is_found_by_its_reference()
    {
        var reference = LessonReference.For(Video, VideoProvider.Sipat, null);

        Assert.True(LessonReference.IsLibrary(reference));
        Assert.Equal(Video, LessonReference.LibraryVideo(reference));
        Assert.False(LessonReference.TryParseExternal(reference, out _, out _));
    }

    [Theory]
    [InlineData(VideoProvider.YouTube)]
    [InlineData(VideoProvider.Vimeo)]
    public void A_video_of_another_place_is_not_of_the_library(VideoProvider provider)
    {
        var reference = LessonReference.For(Video, provider, "abc123");

        Assert.False(LessonReference.IsLibrary(reference));
        Assert.Null(LessonReference.LibraryVideo(reference));
        Assert.True(LessonReference.TryParseExternal(reference, out var found, out var id));
        Assert.Equal((provider, "abc123"), (found, id));
    }

    [Theory]
    [InlineData("catalog:")]
    [InlineData("catalog:abc")]
    [InlineData("demo:abertura")]
    [InlineData("")]
    public void A_reference_that_names_no_video_finds_none(string reference) => Assert.Null(LessonReference.LibraryVideo(reference));
}
