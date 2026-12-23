using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// The preview of a library video, for the operation and for a company in its training editor: a signed link when the
/// storage gives one; without it the API hands the file over itself. A version the video does not have comes as its 720p,
/// which every video has.
/// </summary>
public sealed class GetVideoFile(CatalogAccess access, IVideoLibraryReads library, IPlatformCourseVideoStorage storage, VideoLinkOptions options)
    : IUseCase<GetVideoFileQuery, VideoDelivery>
{
    public async Task<Result<VideoDelivery>> HandleAsync(GetVideoFileQuery query, CancellationToken cancellationToken)
    {
        if (VideoRenditions.FromQuality(query.Quality) is not { } asked) return VideoErrors.FileNotMade;
        var permission = access.Allowed(CatalogPermission.WatchVideo, query.VideoId);
        if (!permission.IsSuccess) return permission.Error;
        if (await library.FindAsync(query.VideoId, cancellationToken) is not { Provider: VideoProvider.Sipat } video) return VideoErrors.NotFound;
        if (RefuseUnready(video.Status) is { } refused) return refused;

        // a version is only there once made (R2 signs a link even for a missing object)
        var missing = (asked == VideoRendition.Fhd1080 && !video.HasFhd1080) || (asked == VideoRendition.Sd480 && !video.HasSd480);
        var rendition = missing ? VideoRendition.Hd720 : asked;
        var link = query.ThroughServer
            ? null
            : await storage.GetPlaybackUrlAsync(video.Id, rendition, options.Preview, cancellationToken);
        return Result<VideoDelivery>.Success(new VideoDelivery(video.Id, rendition, video.ContentType, link, query.ThroughServer));
    }

    private static DomainError? RefuseUnready(PlatformVideoStatus status) => status switch
    {
        PlatformVideoStatus.Processing => VideoErrors.Processing,
        PlatformVideoStatus.Failed => VideoErrors.Failed,
        PlatformVideoStatus.Uploading => VideoErrors.Uploading,
        _ => null,
    };
}
