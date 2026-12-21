namespace SipatOnline.Learning.Application.Captions;

/// <summary>Where the subtitles of a video in one language stand.</summary>
public static class CaptionStatus
{
    public const string Ready = "Ready";

    /// <summary>Transcribed, but nobody speaks in the video (music only): nothing to show.</summary>
    public const string Empty = "Empty";

    public const string Failed = "Failed";

    /// <summary>Asked for by hand from the library: goes ahead of the rest of the queue.</summary>
    public const string Queued = "Queued";

    /// <summary>Made, but turned off by the operation: kept (and downloadable), not shown in the player.</summary>
    public const string Disabled = "Disabled";
}
