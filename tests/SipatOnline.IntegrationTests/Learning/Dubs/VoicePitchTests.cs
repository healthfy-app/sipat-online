using SipatOnline.Learning.Infrastructure.Dubs;

namespace SipatOnline.IntegrationTests.Learning.Dubs;

/// <summary>How high someone speaks, measured on a voice made here.</summary>
public sealed class VoicePitchTests
{
    [Theory]
    [InlineData(95)]
    [InlineData(120)]
    [InlineData(180)]
    [InlineData(220)]
    [InlineData(300)]
    public void The_pitch_of_a_voice_is_how_often_its_wave_repeats(int pitch) =>
        Assert.InRange(VoicePitch.Of(Voices.Speaking(pitch, seconds: 3))!.Value, pitch * 0.97, pitch * 1.03);

    /// <summary>Between two words, and in the weak ones, the music behind is all there is to hear.</summary>
    [Theory]
    [InlineData(115)]
    [InlineData(205)]
    public void The_music_behind_is_not_taken_for_the_voice(int pitch)
    {
        var voice = Voices.Speaking(pitch, seconds: 6);
        var mixed = voice.Select((sample, index) => (short)(sample + Voices.Music(index))).ToArray();

        Assert.InRange(VoicePitch.Of(mixed)!.Value, pitch * 0.95, pitch * 1.05);
    }

    [Fact]
    public void A_noise_silence_or_hardly_a_word_has_none()
    {
        var random = new Random(7);
        var noise = Enumerable.Range(0, VoicePitch.SampleRate * 3).Select(_ => (short)random.Next(-8000, 8000)).ToArray();

        Assert.Null(VoicePitch.Of(noise));
        Assert.Null(VoicePitch.Of(new short[VoicePitch.SampleRate * 3]));
        Assert.Null(VoicePitch.Of(Voices.Speaking(200, seconds: 0.3)));
        Assert.Null(VoicePitch.Of([]));
    }
}
