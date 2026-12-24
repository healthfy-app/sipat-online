using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>What is looked at before the file of a video, however it is sent: who may send it, its title, its duration and its training.</summary>
public sealed class VideoAcceptance(CatalogAccess access, ICourseReads courses)
{
    /// <summary>A video straight into a training is the operation's to send.</summary>
    public async Task<Result<AcceptedVideo>> AcceptAsync(NewVideoDetails video, CancellationToken cancellationToken)
    {
        var permission = video.CourseId is null ? access.Allowed(CatalogPermission.SendVideos, video.OwnerId) : access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (video.CourseId is { } courseId && await courses.FindAsync(courseId, cancellationToken) is null)
            return CatalogErrors.CourseNotFound;
        if (VideoTitle.Of(video.Title) is not { } title) return VideoErrors.TitleInvalid;
        if (!VideoUploadRules.IsDurationValid(video.DurationMilliseconds)) return VideoErrors.DurationInvalid;
        return access.AuthorId is null
            ? CatalogErrors.ActorRequired
            : Result<AcceptedVideo>.Success(new AcceptedVideo(title, video.DurationMilliseconds, video.CourseId, video.OwnerId));
    }
}
