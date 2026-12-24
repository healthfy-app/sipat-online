namespace SipatOnline.Learning.Application.Dubs;

/// <summary>Where a dub is made: the voices and the mixing of the sound.</summary>
public interface IDubStudio
{
    /// <summary>The name of the speaker who plays a role: another one for each role, while the engine has that many.</summary>
    string SpeakerOf(DubRole role);

    /// <summary>Starts the dub of a video.</summary>
    IDubRecording Record(Guid videoId);
}
