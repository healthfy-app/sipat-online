namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>The one switch of the subtitles queue: paused, nothing new is captioned (not even what was asked for).</summary>
public sealed class CaptionQueueStateEntity
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;

    public bool Paused { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
