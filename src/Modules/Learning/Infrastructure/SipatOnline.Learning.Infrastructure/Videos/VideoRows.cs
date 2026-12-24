namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The row of a video of the library read as the video it keeps.</summary>
internal static class VideoRows
{
    /// <summary>How a video still being sent is kept.</summary>
    public const string Uploading = nameof(PlatformVideoStatus.Uploading);

    /// <summary>The videos kept here, not of another site, that are ready to be watched: the ones that are subtitled, dubbed and converted.</summary>
    public static IQueryable<PlatformCourseVideoEntity> OursAndReady(this IQueryable<PlatformCourseVideoEntity> videos) =>
        videos.Where(video => video.Provider == nameof(VideoProvider.Sipat) && video.Status == nameof(PlatformVideoStatus.Ready));

    /// <summary>A video; its games in the middle are the ones it has in the given training (none outside a training).</summary>
    public static PlatformCourseVideo ToDomain(this PlatformCourseVideoEntity entity, Guid? courseId = null) =>
        new(
            entity.Id,
            entity.Title,
            entity.ContentType,
            entity.SizeBytes,
            entity.DurationMilliseconds,
            entity.CreatedAt,
            entity.Checkpoints
                .Where(checkpoint => courseId is not null && checkpoint.CourseId == courseId)
                .OrderBy(checkpoint => checkpoint.TimeMilliseconds)
                .Select(checkpoint => new VideoCheckpoint(checkpoint.TimeMilliseconds, checkpoint.ModuleId))
                .ToArray(),
            // An unknown value is never treated as ready, so it cannot slip into a Day.
            Status: Enum.TryParse<PlatformVideoStatus>(entity.Status, out var status) ? status : PlatformVideoStatus.Failed,
            ProcessingError: entity.ProcessingError,
            HasSd480: entity.HasSd480,
            Provider: Enum.TryParse<VideoProvider>(entity.Provider, out var provider) ? provider : VideoProvider.Sipat,
            ExternalId: entity.ExternalId,
            HasFhd1080: entity.HasFhd1080,
            ThumbnailUpdatedAt: entity.ThumbnailContentType is null ? null : entity.ThumbnailUpdatedAt,
            OwnerTenantId: entity.OwnerTenantId);

    public static PlatformCourseVideoEntity ToEntity(this PlatformCourseVideo video) =>
        new()
        {
            Id = video.Id,
            Title = video.Title,
            ContentType = video.ContentType,
            SizeBytes = video.SizeBytes,
            DurationMilliseconds = video.DurationMilliseconds,
            CreatedAt = video.CreatedAt,
            Status = video.Status.ToString(),
            ProcessingError = video.ProcessingError,
            HasSd480 = video.HasSd480,
            Provider = video.Provider.ToString(),
            ExternalId = video.ExternalId,
            OwnerTenantId = video.OwnerTenantId
        };
}
