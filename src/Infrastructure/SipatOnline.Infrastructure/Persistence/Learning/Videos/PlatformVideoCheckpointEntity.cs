using SipatOnline.Infrastructure.Persistence.Learning.Games;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>A game in the middle of a video, inside one training: the same video in another training has its own.</summary>
public sealed class PlatformVideoCheckpointEntity
{
    public Guid Id { get; set; }

    /// <summary>The training the stop belongs to.</summary>
    public Guid CourseId { get; set; }

    public Guid VideoId { get; set; }

    public Guid ModuleId { get; set; }

    public long TimeMilliseconds { get; set; }

    public PlatformCourseVideoEntity Video { get; set; } = null!;

    public GameModuleEntity Module { get; set; } = null!;
}
