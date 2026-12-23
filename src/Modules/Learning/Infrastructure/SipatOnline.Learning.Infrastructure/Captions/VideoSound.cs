using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Where ffmpeg hears a video. It reads only the sound straight from a signed link; a local storage hands over the file
/// instead, copied to the work folder.
/// </summary>
public sealed class VideoSound(IPlatformCourseVideoStorage storage, VideoCaptionOptions options)
{
    public async Task<string> InputAsync(Guid videoId, string folder, CancellationToken cancellationToken)
    {
        if (await storage.GetPlaybackUrlAsync(videoId, VideoRendition.Hd720, options.SoundLinkLasts, cancellationToken) is { } link)
            return link.AbsoluteUri;

        await using var source = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, cancellationToken)
            ?? throw new InvalidOperationException("O arquivo do vídeo não foi encontrado.");
        var path = Path.Combine(folder, "video.mp4");
        await using var copy = File.Create(path);
        await source.CopyToAsync(copy, cancellationToken);
        return path;
    }
}
