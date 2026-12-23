namespace SipatOnline.Learning.Application.Dubs;

/// <summary>Where a dub is made: the voices and the mixing of the sound.</summary>
public interface IDubStudio
{
    /// <summary>The name of the speaker behind a voice ("female" or "male").</summary>
    string SpeakerOf(string voice);

    /// <summary>Starts the dub of a video. What it makes on the way goes away when it is left.</summary>
    IDubRecording Record(Guid videoId);
}
