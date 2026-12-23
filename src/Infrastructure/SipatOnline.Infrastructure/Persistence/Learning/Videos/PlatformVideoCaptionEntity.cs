using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// The subtitles of a video in one language, as WebVTT. One row per video and language: the Portuguese one is made from
/// the speech, other languages can be added later (a translation of the same cues, with the same times).
/// </summary>
public sealed class PlatformVideoCaptionEntity
{
    public Guid VideoId { get; set; }

    /// <summary>One of <see cref="CaptionLanguages"/>.</summary>
    public string Language { get; set; } = CaptionLanguages.Portuguese;

    /// <summary>One of <see cref="CaptionStatus"/>.</summary>
    public string Status { get; set; } = CaptionStatus.Ready;

    public string? Vtt { get; set; }

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>What made a translation: the model's name, or <see cref="VideoCaption.ManualEngine"/> for a file sent by the operation.</summary>
    public string? Engine { get; set; }

    /// <summary>Corrected by a person: the automatic translation leaves it alone unless someone asks for a new one.</summary>
    public bool Revised { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// When the operation put it at the front of the queue ("Passar na frente"). It counts only while it is not older
    /// than <see cref="UpdatedAt"/>: asked again or tried, the item goes back to its normal turn.
    /// </summary>
    public DateTimeOffset? PrioritizedAt { get; set; }
}
