using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// What every uploaded video goes through, however it was sent: the title, duration, course and operator checks, and
/// its entry in the library (with its place in the conversion queue and its audit line) in one transaction.
/// </summary>
public sealed class NewVideos(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IApplicationUnitOfWork unitOfWork,
    IVideoConversionQueue conversionQueue)
{
    private const int MaximumTitleLength = 200;
    private const long MaximumDurationMilliseconds = 86_400_000;

    /// <summary>With conversion on, the upload waits in the work folder and only the converted files reach the storage.</summary>
    public bool Converts => conversionQueue.IsEnabled;

    /// <summary>The title, duration, course and operator checks every new uploaded video goes through.</summary>
    public async Task<Result<(string Title, Guid ActorId)>> ValidateAsync(
        Guid? courseId,
        string? title,
        long durationMilliseconds,
        CancellationToken cancellationToken)
    {
        if (courseId is { } requestedCourseId &&
            await catalogStore.FindCourseAsync(requestedCourseId, cancellationToken) is null)
        {
            return CourseNotFound<(string, Guid)>();
        }

        var normalizedTitle = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > MaximumTitleLength)
        {
            return VideoTitleInvalid<(string, Guid)>();
        }

        if (durationMilliseconds is < 1 or > MaximumDurationMilliseconds)
        {
            return Failure<(string, Guid)>(
                "learning.platform_course.video_duration_invalid",
                "A duração do vídeo deve estar entre 1 milissegundo e 24 horas.");
        }

        if (!Guid.TryParse(access.UserId, out var actorId))
        {
            return ActorRequired<(string, Guid)>();
        }

        return Result<(string Title, Guid ActorId)>.Success((normalizedTitle, actorId));
    }

    /// <summary>
    /// The video in the library (in place of the "Uploading" entry when <paramref name="replacesUploading"/>), in the
    /// conversion queue when it converts, and its audit line; all or nothing.
    /// </summary>
    public async Task RegisterAsync(
        PlatformCourseVideo video,
        Guid? courseId,
        Guid actorId,
        bool replacesUploading,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (replacesUploading)
        {
            await catalogStore.DeleteUploadingVideoAsync(video.Id, cancellationToken);
        }

        await catalogStore.AddVideoAsync(video, courseId, cancellationToken);
        if (video.Status == PlatformVideoStatus.Processing)
        {
            await conversionQueue.EnqueueAsync(video.Id, cancellationToken);
        }

        await access.WriteAsync(
            actorId.ToString("D"), "learning.platform_course.video_uploaded", "platform_course_video", video.Id, access.Now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<PlatformCourseVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        catalogStore.FindVideoAsync(videoId, cancellationToken);

    /// <summary>Whether the video made it to the library; after a failure, a lookup that fails too says no (orphaned upload).</summary>
    public async Task<bool> IsRegisteredAsync(Guid videoId)
    {
        try
        {
            return await catalogStore.FindVideoAsync(videoId, CancellationToken.None) is not null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Cleanup after a failure: when the lookup fails too, the upload is treated as orphaned.
            return false;
        }
    }
}
