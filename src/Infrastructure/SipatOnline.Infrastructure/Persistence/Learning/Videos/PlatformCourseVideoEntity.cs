using SipatOnline.Infrastructure.Persistence.Learning.Catalog;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformCourseVideoEntity
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public long DurationMilliseconds { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Ready, Processing or Failed (see <c>PlatformVideoStatus</c>).</summary>
    public string Status { get; set; } = "Ready";

    public string? ProcessingError { get; set; }

    public bool HasSd480 { get; set; }

    /// <summary>The 1080p exists in the storage (new uploads whose original is taller than 720 lines).</summary>
    public bool HasFhd1080 { get; set; }

    /// <summary>Sipat (uploaded file), YouTube or Vimeo (see <c>VideoProvider</c>).</summary>
    public string Provider { get; set; } = "Sipat";

    /// <summary>The video id at the external provider; null for uploaded files.</summary>
    public string? ExternalId { get; set; }

    /// <summary>The picture shown for the video (its file is in <see cref="PlatformVideoThumbnailEntity"/>); null shows a frame of the video itself.</summary>
    public string? ThumbnailContentType { get; set; }

    public DateTimeOffset? ThumbnailUpdatedAt { get; set; }

    /// <summary>The company that sent the video (its own, private to it); null for the operation's library.</summary>
    public Guid? OwnerTenantId { get; set; }

    public ICollection<PlatformCourseVideoLinkEntity> CourseLinks { get; set; } = [];

    public ICollection<PlatformVideoCheckpointEntity> Checkpoints { get; set; } = [];
}
