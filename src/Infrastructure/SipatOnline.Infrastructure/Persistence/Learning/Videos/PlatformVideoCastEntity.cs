namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>The people who speak in a video of ours, heard once, and the voice each one is dubbed in.</summary>
public sealed class PlatformVideoCastEntity
{
    public Guid VideoId { get; set; }

    /// <summary>In the order they come in: <c>[{"Number":1,"Voice":"female","Place":0},…]</c>.</summary>
    public string PeopleJson { get; set; } = "[]";

    /// <summary>When each person speaks, in seconds and in order: <c>[[start,end,person],…]</c>.</summary>
    public string TurnsJson { get; set; } = "[]";

    public DateTimeOffset UpdatedAt { get; set; }
}
