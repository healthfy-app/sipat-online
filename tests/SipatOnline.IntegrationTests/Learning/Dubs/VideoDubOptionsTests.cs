using SipatOnline.Learning.Domain.Dubs;
using SipatOnline.Learning.Infrastructure.Dubs;

namespace SipatOnline.IntegrationTests.Learning.Dubs;

public sealed class VideoDubOptionsTests
{
    [Fact]
    public void Each_role_has_its_speaker_and_the_first_are_the_ones_every_dub_had()
    {
        var options = new VideoDubOptions { FemaleSpeakers = "celeste, estrella" };

        Assert.True(options.IsValid);
        Assert.Equal(["celeste", "estrella", "celeste"], Enumerable.Range(0, 3).Select(place => options.SpeakerOf(new DubRole("female", place))));
        Assert.Equal("javier", options.SpeakerOf(DubRole.First("male")));
        Assert.False(new VideoDubOptions { MaleSpeakers = " , " }.IsValid);
        Assert.False(new VideoDubOptions { SpokenKept = TimeSpan.Zero }.IsValid);
    }
}
