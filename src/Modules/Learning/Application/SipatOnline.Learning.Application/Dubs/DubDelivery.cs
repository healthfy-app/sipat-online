using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// The dubbed sound of a video, handed over: a link to the storage, or the file through the API where there are no links
/// or the player does not reach the storage.
/// </summary>
public sealed class DubDelivery(IDubJobs dubs, VideoHandover files)
{
    public async Task<Result<VideoDelivery>> OfAsync(
        Guid videoId, string language, TimeSpan linkLasts, bool throughServer, CancellationToken cancellationToken)
    {
        if (DubLanguages.RenditionOf(language) is not { } rendition || !await dubs.HasAudioAsync(videoId, language, cancellationToken))
            return VideoErrors.FileNotMade;
        return Result<VideoDelivery>.Success(await files.OfAsync(videoId, rendition, sentAs: null, linkLasts, throughServer, cancellationToken));
    }
}
