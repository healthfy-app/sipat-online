namespace SipatOnline.Learning.Domain.Captions;

/// <summary>What a try of the queue gave: the subtitles, that nobody speaks in the video, or the reason there are none.</summary>
public sealed record CaptionOutcome
{
    private CaptionOutcome(string status, string? vtt = null, string? engine = null, string? error = null) =>
        (Status, Vtt, Engine, Error) = (status, vtt, engine, error);

    /// <summary>Nobody speaks in the video.</summary>
    public static CaptionOutcome NoSpeech { get; } = new(CaptionStatus.Empty);

    /// <summary>What the subtitles become, one of <see cref="CaptionStatus"/>.</summary>
    public string Status { get; }

    public string? Vtt { get; }

    /// <summary>The model that made a translation; null for what was heard in the video.</summary>
    public string? Engine { get; }

    public string? Error { get; }

    public static CaptionOutcome Made(string vtt, string? engine = null) => new(CaptionStatus.Ready, vtt, engine);

    public static CaptionOutcome Failed(string error) => new(CaptionStatus.Failed, error: error);
}
