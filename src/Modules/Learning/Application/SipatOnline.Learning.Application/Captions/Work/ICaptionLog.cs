namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>What the subtitles queue reports as it works.</summary>
public interface ICaptionLog
{
    /// <summary>The Portuguese subtitles of a video were made, or nobody speaks in it.</summary>
    void Captioned(Guid videoId, bool hasSpeech);

    void NotCaptioned(Guid videoId, Exception exception);

    void Translated(Guid videoId, string language);

    void NotTranslated(Guid videoId, string language, Exception exception);

    /// <summary>The whole queue waits: once for all of it, not once per video.</summary>
    void Held(DateTimeOffset resumeAt, bool daily);
}
