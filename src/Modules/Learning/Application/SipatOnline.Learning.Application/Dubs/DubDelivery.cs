using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The dubbed sound of a video, handed over: a link to the storage, or the file through the API where there are no links.</summary>
public sealed class DubDelivery(IDubJobs dubs, IPlatformCourseVideoStorage storage)
{
    public async Task<Result<VideoDelivery>> OfAsync(Guid videoId, string language, TimeSpan linkLasts, CancellationToken cancellationToken)
    {
        if (DubLanguages.RenditionOf(language) is not { } rendition || !await dubs.HasAudioAsync(videoId, language, cancellationToken))
            return VideoErrors.FileNotMade;
        var link = await storage.GetPlaybackUrlAsync(videoId, rendition, linkLasts, cancellationToken);
        return Result<VideoDelivery>.Success(new VideoDelivery(videoId, rendition, "audio/mp4", link, ThroughServer: false));
    }
}
