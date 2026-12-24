using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Dubs;

public sealed class VideoDubTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Asked_again_it_waits_with_every_try_back_and_keeps_the_sound_it_had()
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        Record(dub, DubOutcome.Made("speaker-a", 120), Now);
        Record(dub, DubOutcome.Failed("x"), Now.AddMinutes(1));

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
        Record(dub, DubOutcome.Made("speaker-a", 120), Now);

        Record(dub, DubOutcome.Failed(new string('x', 600)), Now.AddMinutes(1));

        Assert.Equal(1, dub.Attempts);
        Assert.Equal(500, dub.Error!.Length);
        Assert.Equal("speaker-a", dub.Speaker);
        Assert.Equal(120, dub.Characters);
    }

    [Theory]
    [InlineData(true, "speaker-b", 90)]
    [InlineData(false, "speaker-a", 120)]
    public void Asked_again_during_a_try_it_goes_on_waiting_for_the_newer_request(bool made, string speaker, int characters)
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        Record(dub, DubOutcome.Made("speaker-a", 120), Now);
        var answered = new AskedDub(DubVoices.Each, Now);
        dub.Request(DubVoices.Male, Now.AddMinutes(1));

        dub.Record(made ? DubOutcome.Made("speaker-b", 90) : DubOutcome.Failed("x"), answered, Now.AddMinutes(2));

        Assert.Equal((DubStatus.Queued, null, 0), (dub.Status, dub.Error, dub.Attempts));
        Assert.Equal((speaker, characters, Now.AddMinutes(1)), (dub.Speaker, dub.Characters, dub.UpdatedAt));
    }

    [Fact]
    public void Put_in_front_keeps_when_it_was_asked()
    {
        var dub = new VideoDub(Guid.NewGuid(), "es");
        dub.Request(null, Now);

        dub.PutInFront(Now.AddMinutes(5));

        Assert.Equal(Now, dub.UpdatedAt);
        Assert.Equal(Now.AddMinutes(5), dub.PrioritizedAt);
        Assert.Equal(DubVoices.Each, dub.Voice);
    }

    [Fact]
    public void Only_spanish_has_a_voice() =>
        Assert.Equal([true, false, false], new[] { "es", "en", "libras" }.Select(language => DubLanguages.RenditionOf(language) is not null));

    /// <summary>What a try gave to the last request.</summary>
    private static void Record(VideoDub dub, DubOutcome outcome, DateTimeOffset now) =>
        dub.Record(outcome, new AskedDub(DubVoices.Kept(dub.Voice), dub.UpdatedAt), now);
}
