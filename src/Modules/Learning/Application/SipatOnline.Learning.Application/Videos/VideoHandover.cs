using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// Hands over a file of a video to whoever may watch it, which was already decided: a link to the storage or, when it gives
/// none or the player does not reach it (a blocked or filtered network), the file through the API.
/// </summary>
public sealed class VideoHandover(IPlatformCourseVideoStorage storage)
{
    /// <param name="sentAs">The type the video was sent with; null for a sound, which was never sent.</param>
    /// <param name="linkLasts">For how long the link plays.</param>
    public async Task<VideoDelivery> OfAsync(
        Guid videoId, VideoRendition rendition, string? sentAs, TimeSpan linkLasts, bool throughServer, CancellationToken cancellationToken)
    {
        var link = throughServer ? null : await storage.GetPlaybackUrlAsync(videoId, rendition, linkLasts, cancellationToken);
        return new VideoDelivery(videoId, rendition, VideoRenditions.ContentType(rendition, sentAs), link, throughServer,
            (from, to, stop) => storage.OpenRangeAsync(videoId, rendition, from, to, stop));
    }
}
