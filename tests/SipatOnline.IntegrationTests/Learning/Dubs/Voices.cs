using SipatOnline.Learning.Infrastructure.Dubs;

namespace SipatOnline.IntegrationTests.Learning.Dubs;

/// <summary>Voices made by hand: a wave with the overtones a throat gives it, louder and weaker with each syllable, that stops for breath.</summary>
internal static class Voices
{
    public static short[] Speaking(double pitch, double seconds) =>
        Enumerable.Range(0, (int)(seconds * VoicePitch.SampleRate)).Select(index => Sample(pitch, index / (double)VoicePitch.SampleRate)).ToArray();

    /// <summary>A chord held behind the voice, about 12 dB below it.</summary>
    public static double Music(int index) =>
        new[] { 131, 196, 330 }.Sum(note => 700 * Math.Sin(2 * Math.PI * note * index / VoicePitch.SampleRate));

    private static short Sample(double pitch, double at)
    {
        if (at % 1 > 0.8) return 0;

        var syllable = Math.Pow(Math.Sin(Math.PI * 4 * at), 2);
        // the overtones near 500 and 1500 hertz sound the loudest, as in an open vowel
        var wave = Enumerable.Range(1, 12).Sum(overtone =>
        {
            var frequency = pitch * overtone;
            var loudness = 0.4 / overtone + Math.Exp(-Math.Pow((frequency - 500) / 200, 2)) + 0.5 * Math.Exp(-Math.Pow((frequency - 1500) / 250, 2));
            return loudness * Math.Sin(2 * Math.PI * frequency * at);
        });
        return (short)(wave * syllable * 4000);
    }
}
