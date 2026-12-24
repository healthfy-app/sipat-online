using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// How every uploaded video enters the library, however it was sent: with its place in the conversion queue, in its
/// training and in the history, in one transaction.
/// </summary>
public sealed class NewVideos(
    CatalogAccess access,
    IVideoLibraryStore library,
    ITrainingGrids grids,
    IVideoConversionQueue conversion,
    ICompanyVideoAccounts accounts,
    AuditedChange changes)
{
    /// <summary>With conversion on, the upload waits in the work folder and only the converted files reach the storage.</summary>
    public bool Converts => conversion.IsEnabled;

    /// <summary>
    /// The video in the library (in place of the "Uploading" entry when <paramref name="replacesUploading"/>). Refused, with
    /// nothing kept, when it is a company's and does not fit in its room.
    /// </summary>
    public async Task<Result<PlatformCourseVideo>> RegisterAsync(
        Guid videoId, AcceptedVideo accepted, StoredPlatformVideo file, bool replacesUploading, CancellationToken cancellationToken)
    {
        var video = new PlatformCourseVideo(
            videoId, accepted.Title, file.ContentType, file.SizeBytes, accepted.DurationMilliseconds, access.Now, [],
            Status: Converts ? PlatformVideoStatus.Processing : PlatformVideoStatus.Ready, OwnerTenantId: accepted.OwnerId);
        var registered = await changes.RunAsync(
            async token =>
            {
                if (await NoRoomAsync(video, token) is { } refused) return refused;
                if (replacesUploading) await library.DeleteUploadingAsync(videoId, token);
                await library.AddAsync(video, token);
                if (accepted.CourseId is { } courseId) await grids.ChangeAsync(courseId, grid => grid.Adding(videoId), token);
                if (Converts) await conversion.EnqueueAsync(videoId, token);
                return Result<PlatformCourseVideo>.Success(video);
            },
            _ => access.Line("learning.platform_course.video_uploaded", "platform_course_video", videoId),
            cancellationToken);
        if (registered.IsSuccess && Converts) conversion.Wake();
        return registered;
    }

    /// <summary>Looked at with the size that arrived, and one video of the company after the other: two sent together do not share the same room.</summary>
    private async Task<DomainError?> NoRoomAsync(PlatformCourseVideo video, CancellationToken cancellationToken)
    {
        if (video.OwnerTenantId is not { } company) return null;
        await accounts.HoldAsync(company, cancellationToken);
        var room = await accounts.RoomAsync(company, except: video.Id, cancellationToken);
        return room.Fits(video.SizeBytes) ? null : CompanyVideoErrors.QuotaExceeded(room.UsedBytes, room.QuotaBytes);
    }
}
