using SipatOnline.Learning.Infrastructure.Captions;

namespace SipatOnline.IntegrationTests.Learning.Captions;

/// <summary>The ffmpeg filter that lays the sentences of a dub on the original.</summary>
public sealed class DubFilterTests
{
    [Fact]
    public void The_filter_lowers_the_original_and_lays_each_clip_at_its_time()
    {
        var filter = DubFilter.For([new DubClip("a.mp3", 1.36, 1.0), new DubClip("b.mp3", 6.22, 1.25)], 0.12);

        Assert.Contains("[0:a]aresample=44100,aformat=sample_fmts=fltp:channel_layouts=stereo,volume=0.12[bg];", filter);
        Assert.Contains("atempo=1,adelay=1360:all=1[d0];", filter);
        Assert.Contains("atempo=1.25,adelay=6220:all=1[d1];", filter);
        Assert.EndsWith("[bg][d0][d1]amix=inputs=3:duration=first:normalize=0:dropout_transition=0[out]", filter);
    }
}
