using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// What every uploaded video goes through, however it was sent: who may send it, its title, duration and course, and its
/// entry in the library (with its place in the conversion queue and its audit line) in one transaction.
/// </summary>
public sealed class NewVideos(
    CatalogAccess access,
    ICourseReads courses,
    IVideoLibraryStore library,
    ITrainingGrids grids,
    IVideoConversionQueue conversion,
    IApplicationUnitOfWork unitOfWork)
{
    /// <summary>With conversion on, the upload waits in the work folder and only the converted files reach the storage.</summary>
    public bool Converts => conversion.IsEnabled;

    /// <summary>The checks before the file is looked at. A video straight into a training is the operation's to send.</summary>
    public async Task<Result<AcceptedVideo>> AcceptAsync(NewVideoDetails video, CancellationToken cancellationToken)
    {
        var permission = video.CourseId is null ? access.Allowed(CatalogPermission.SendVideos, video.OwnerId) : access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (video.CourseId is { } courseId && await courses.FindAsync(courseId, cancellationToken) is null)
            return CatalogErrors.CourseNotFound;
        if (VideoTitle.Of(video.Title) is not { } title) return VideoErrors.TitleInvalid;
        if (!VideoUploadRules.IsDurationValid(video.DurationMilliseconds)) return VideoErrors.DurationInvalid;
        return Guid.TryParse(access.UserId, out var sentBy)
            ? Result<AcceptedVideo>.Success(new AcceptedVideo(title, video.DurationMilliseconds, video.CourseId, video.OwnerId, sentBy))
            : CatalogErrors.ActorRequired;
    }

    /// <summary>
    /// The video in the library (in place of the "Uploading" entry when <paramref name="replacesUploading"/>), in the
    /// conversion queue when it converts, and its audit line; all or nothing.
    /// </summary>
    public async Task<PlatformCourseVideo> RegisterAsync(
        Guid videoId, AcceptedVideo accepted, StoredPlatformVideo file, bool replacesUploading, CancellationToken cancellationToken)
    {
        var video = new PlatformCourseVideo(
            videoId, accepted.Title, file.ContentType, file.SizeBytes, accepted.DurationMilliseconds, access.Now, [],
            Status: Converts ? PlatformVideoStatus.Processing : PlatformVideoStatus.Ready, OwnerTenantId: accepted.OwnerId);
        await using (var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            if (replacesUploading) await library.DeleteUploadingAsync(videoId, cancellationToken);
            await library.AddAsync(video, cancellationToken);
            if (accepted.CourseId is { } courseId) await grids.ChangeAsync(courseId, grid => grid.Adding(videoId), cancellationToken);
            if (Converts) await conversion.EnqueueAsync(videoId, cancellationToken);
            await access.WriteAsync(
                accepted.SentBy.ToString("D"), "learning.platform_course.video_uploaded", "platform_course_video", videoId, access.Now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        if (Converts) conversion.Wake();
        return video;
    }
}
