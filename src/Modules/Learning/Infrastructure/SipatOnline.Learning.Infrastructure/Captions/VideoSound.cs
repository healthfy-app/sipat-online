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

/// <summary>Where ffmpeg hears a video, and where a new sound of it is kept.</summary>
public sealed class VideoSound(IPlatformCourseVideoStorage storage, VideoCaptionOptions options)
{
    /// <summary>
    /// What ffmpeg reads the sound from: a signed link, straight from the storage; a local storage hands over the file
    /// instead, copied to <paramref name="folder"/>.
    /// </summary>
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

    /// <summary>Keeps the file as <paramref name="rendition"/> of the video.</summary>
    public Task KeepAsync(Guid videoId, VideoRendition rendition, string path, CancellationToken cancellationToken) =>
        storage.SaveRenditionAsync(videoId, rendition, path, cancellationToken);
}
