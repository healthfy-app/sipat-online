using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class VideoDubTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Asked_again_it_waits_with_every_try_back_and_keeps_the_sound_it_had()
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        dub.Record(DubStatus.Ready, null, 120, "speaker-a", Now);
        dub.Record(DubStatus.Failed, "x", null, null, Now.AddMinutes(1));

        dub.Request(" MALE ", Now.AddMinutes(2));

        Assert.Equal(DubStatus.Queued, dub.Status);
        Assert.Equal(DubVoices.Male, dub.Voice);
        Assert.Null(dub.Error);
        Assert.Equal(0, dub.Attempts);
        Assert.True(dub.HasAudio);
        Assert.Equal(Now.AddMinutes(2), dub.UpdatedAt);
    }

    [Fact]
    public void A_failed_try_spends_an_attempt_and_keeps_the_voice_that_spoke()
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        dub.Record(DubStatus.Ready, null, 120, "speaker-a", Now);

        dub.Record(DubStatus.Failed, new string('x', 600), null, null, Now.AddMinutes(1));

        Assert.Equal(1, dub.Attempts);
        Assert.Equal(500, dub.Error!.Length);
        Assert.Equal("speaker-a", dub.Speaker);
        Assert.Equal(120, dub.Characters);
    }

    [Fact]
    public void Put_in_front_keeps_when_it_was_asked()
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        dub.Request(null, Now);

        dub.PutInFront(Now.AddMinutes(5));

        Assert.Equal(Now, dub.UpdatedAt);
        Assert.Equal(Now.AddMinutes(5), dub.PrioritizedAt);
        Assert.Equal(DubVoices.Female, dub.Voice);
    }

    [Fact]
    public void Only_spanish_has_a_voice() =>
        Assert.Equal([true, false, false], new[] { "es", "en", "libras" }.Select(language => DubLanguages.RenditionOf(language) is not null));
}
