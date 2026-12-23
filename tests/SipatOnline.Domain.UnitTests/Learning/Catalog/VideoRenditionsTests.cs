using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

public sealed class VideoRenditionsTests
{
    [Theory]
    [InlineData(VideoRendition.Fhd1080, "1080p")]
    [InlineData(VideoRendition.Hd720, "720p")]
    [InlineData(VideoRendition.Sd480, "480p")]
    public void Each_version_of_the_picture_is_asked_for_by_its_own_name(VideoRendition version, string quality)
    {
        Assert.Equal(quality, VideoRenditions.QualityOf(version));
        Assert.Equal(version, VideoRenditions.FromQuality(quality));
    }

    [Fact]
    public void A_sound_has_no_quality_and_who_asks_for_none_gets_the_one_every_video_has()
    {
        Assert.Null(VideoRenditions.QualityOf(VideoRendition.DubEs));
        Assert.Equal(VideoRendition.Hd720, VideoRenditions.FromQuality(null));
        Assert.Null(VideoRenditions.FromQuality("4k"));
    }
}
