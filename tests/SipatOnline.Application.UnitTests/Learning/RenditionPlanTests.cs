using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class RenditionPlanTests
{
    [Fact]
    public void A_video_already_online_only_gains_the_480p() =>
        Assert.Equal([VideoRendition.Sd480], RenditionPlan.ForReadyVideo().Renditions);

    [Theory]
    [InlineData(1080, true)]
    [InlineData(721, true)]
    [InlineData(720, false)]
    [InlineData(480, false)]
    [InlineData(null, false)]
    public void A_new_upload_gains_the_1080p_only_when_its_original_is_taller_than_720_lines(int? lines, bool makesFhd1080)
    {
        var plan = RenditionPlan.ForUpload(lines);

        Assert.False(plan.AddsSd480Only);
        Assert.Equal(makesFhd1080, plan.MakesFhd1080);
        // the 480p always comes with it: it is what a weak connection steps down to
        Assert.Equal(
            makesFhd1080
                ? [VideoRendition.Hd720, VideoRendition.Sd480, VideoRendition.Fhd1080]
                : new[] { VideoRendition.Hd720, VideoRendition.Sd480 },
            plan.Renditions);
    }
}
