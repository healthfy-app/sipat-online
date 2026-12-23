using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The operator's preview of a library video, and the company's in its training editor.</summary>
public sealed class VideoPreview(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IPlatformCourseVideoStorage videoStorage)
{
    /// <summary>A signed link when the storage gives one; without it the API hands the file over itself.</summary>
    /// <param name="rendition">The version asked for; one the video does not have comes as its 720p, which every video has.</param>
    /// <param name="throughServer">The player could not reach the storage and asks for the file through the API: no link is given.</param>
    public async Task<Result<VideoDelivery>> GetFileAsync(
        Guid videoId,
        CancellationToken cancellationToken,
        VideoRendition rendition = VideoRendition.Hd720,
        bool throughServer = false)
    {
        var permission = access.Allowed(CatalogPermission.WatchVideo, videoId);
        if (!permission.IsSuccess)
        {
            return Result<VideoDelivery>.Failure(permission.Error);
        }

        var video = await catalogStore.FindVideoAsync(videoId, cancellationToken);
        if (video is null || video.Provider != VideoProvider.Sipat)
        {
            return VideoErrors.NotFound;
        }

        switch (video.Status)
        {
            case PlatformVideoStatus.Processing:
                return VideoErrors.Processing;
            case PlatformVideoStatus.Failed:
                return VideoErrors.Failed;
            case PlatformVideoStatus.Uploading:
                return VideoErrors.Uploading;
        }

        // a version is only there once made (R2 signs a link even for a missing object)
        if ((rendition == VideoRendition.Fhd1080 && !video.HasFhd1080) || (rendition == VideoRendition.Sd480 && !video.HasSd480))
        {
            rendition = VideoRendition.Hd720;
        }

        var link = throughServer
            ? null
            : await videoStorage.GetPlaybackUrlAsync(videoId, rendition, CatalogLinkLifetimes.Preview, cancellationToken);
        return Result<VideoDelivery>.Success(new VideoDelivery(videoId, rendition, video.ContentType, link, throughServer));
    }
}
