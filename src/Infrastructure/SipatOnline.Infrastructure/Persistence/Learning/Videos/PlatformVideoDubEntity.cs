using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// The dubbed sound of a video in one language: one audio file (the voices over the original, turned down), stored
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

    /// <summary>The voices that spoke it, by comma; null while there is no sound.</summary>
    public string? Speaker { get; set; }

    /// <summary>What it was asked in, one of <see cref="DubVoices"/> (null: from before there was a choice).</summary>
    public string? Voice { get; set; }

    /// <summary>How many characters it speaks: what the voices are billed by.</summary>
    public int Characters { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; set; }
}
