using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// How the dub of a video sounds. The voices are models on the Workers AI account of the subtitles
/// (<see cref="VideoCaptionOptions"/>): the dubs wait in the same queue, and are off with it.
/// </summary>
public sealed class VideoDubOptions
{
    public const string SectionName = "SipatOnline:Dubs";

    /// <summary>
    /// The women's voices of Aura-2 in Spanish, by comma, each person of a video in another one. The first is the usual; the
    /// others go from the most to the least different from it, by how Deepgram describes them.
    /// </summary>
    public string FemaleSpeakers { get; set; } = "celeste,estrella,selena,diana,carina";

    /// <summary>The men's, in the same way.</summary>
    public string MaleSpeakers { get; set; } = "javier,sirio,aquila,nestor,alvaro";

    /// <summary>The model that tells the people of a video apart, billed by the minute of sound: once for each video.</summary>
    public string PeopleModel { get; set; } = "@cf/deepgram/nova-3";

    /// <summary>The most it takes to listen to a whole video.</summary>
    public TimeSpan PeopleTimeout { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// How loud the original stays under the dubbed voice (1 = as it is). 0.06 is 24 dB down: the original is also a
    /// voice, and a voice under a voice needs more room than the 20 dB that is enough for music under speech.
    /// </summary>
    public double OriginalVolume { get; set; } = 0.06;

    /// <summary>The most a spoken sentence is sped up to fit the time of the original one.</summary>
    public double MaximumSpeed { get; set; } = 1.35;

    /// <summary>The most one sentence takes to be spoken.</summary>
    public TimeSpan VoiceTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>How long the sentences spoken for a video wait to be used again (see <see cref="SpokenSentences"/>).</summary>
    public TimeSpan SpokenKept { get; set; } = TimeSpan.FromDays(7);

    public DubSettings Settings => new(MaximumSpeed);

    public bool IsValid =>
        MaximumSpeed >= 1 && OriginalVolume >= 0 && NamesOf(FemaleSpeakers).Length > 0 && NamesOf(MaleSpeakers).Length > 0
        && new[] { PeopleTimeout, VoiceTimeout, SpokenKept }.All(time => time > TimeSpan.Zero);

    /// <summary>The speaker of a role. With more people than voices of that kind, they go around again.</summary>
    public string SpeakerOf(DubRole role)
    {
        var names = NamesOf(role.Voice == DubVoices.Male ? MaleSpeakers : FemaleSpeakers);
        return names[role.Place % names.Length];
    }

    private static string[] NamesOf(string speakers) =>
        speakers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
