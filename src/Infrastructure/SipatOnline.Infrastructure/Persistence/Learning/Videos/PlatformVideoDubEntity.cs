using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// The dubbed sound of a video in one language: one audio file (the voice over the original, turned down), stored
/// beside the video. The picture is never touched; the player plays this file in step with it.
/// </summary>
public sealed class PlatformVideoDubEntity
{
    public Guid VideoId { get; set; }

    public string Language { get; set; } = "es";

    /// <summary>One of <see cref="DubStatus"/>.</summary>
    public string Status { get; set; } = DubStatus.Queued;

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>The voice that spoke it.</summary>
    public string? Speaker { get; set; }

    /// <summary>The voice asked for, one of <see cref="DubVoices"/> (null: the one of every dub so far, a woman's).</summary>
    public string? Voice { get; set; }

    /// <summary>How many characters were spoken: what the voice is billed by.</summary>
    public int Characters { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; set; }
}
