namespace SipatOnline.Learning.Domain.Catalog;

public sealed record PlatformCourseVideo(
    Guid Id,
    string Title,
    string ContentType,
    long SizeBytes,
    long DurationMilliseconds,
    DateTimeOffset CreatedAt,
    IReadOnlyList<VideoCheckpoint> Checkpoints,
    Guid? LessonId = null,
    string? LibraryTitle = null,
    PlatformVideoStatus Status = PlatformVideoStatus.Ready,
    string? ProcessingError = null,
    bool HasSd480 = false,
    VideoProvider Provider = VideoProvider.Sipat,
    string? ExternalId = null,
    bool HasFhd1080 = false,
    // when a picture was chosen for the video; null shows a frame of the video itself
    DateTimeOffset? ThumbnailUpdatedAt = null,
    // the company a video sent by a company belongs to, saved with the video itself so it is never public in between
    Guid? OwnerTenantId = null);
