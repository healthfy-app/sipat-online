namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>The picture chosen for a video, kept apart so listing videos never loads it.</summary>
public sealed class PlatformVideoThumbnailEntity
{
    public Guid VideoId { get; set; }

    public byte[] Data { get; set; } = [];
}
