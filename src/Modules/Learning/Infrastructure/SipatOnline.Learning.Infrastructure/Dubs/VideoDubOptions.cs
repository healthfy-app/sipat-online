using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// How the dub of a video sounds. The voices are models on the Workers AI account of the subtitles
/// (<see cref="VideoCaptionOptions"/>): the dubs wait in the same queue, and are off with it.
/// </summary>
public sealed class VideoDubOptions
{
    public const string SectionName = "SipatOnline:Dubs";

    /// <summary>The Aura-2 voice of the dub (Spanish: aquila, celeste, carina, diana, selena, estrella, sirio, nestor, alvaro, javier).</summary>
    public string Speaker { get; set; } = "celeste";

    /// <summary>The Aura-2 voice of the dub when a man's voice is asked for.</summary>
    public string MaleSpeaker { get; set; } = "javier";

    /// <summary>
    /// How loud the original stays under the dubbed voice (1 = as it is). 0.06 is 24 dB down: the original is also a
    /// voice, and a voice under a voice needs more room than the 20 dB that is enough for music under speech.
    /// </summary>
    public double OriginalVolume { get; set; } = 0.06;

    /// <summary>The most a spoken sentence is sped up to fit the time of the original one.</summary>
    public double MaximumSpeed { get; set; } = 1.35;

    /// <summary>The most one sentence takes to be spoken.</summary>
    public TimeSpan VoiceTimeout { get; set; } = TimeSpan.FromMinutes(2);

    public DubSettings Settings => new(MaximumSpeed);

    public bool IsValid => MaximumSpeed >= 1 && OriginalVolume >= 0 && VoiceTimeout > TimeSpan.Zero;
}
