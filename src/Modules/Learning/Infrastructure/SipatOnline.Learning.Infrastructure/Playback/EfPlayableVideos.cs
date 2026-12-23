using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Playback;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>What the player needs of a video: the versions it has, and the languages it can be read and heard in.</summary>
public sealed class EfPlayableVideos(PlatformDbContext db) : IPlayableVideos
{
    public Task<PlayableVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        OneAsync(db.PlatformCourseVideos.Where(video => video.Id == videoId), cancellationToken);

    public Task<PlayableVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken)
    {
        var name = provider.ToString();
        return OneAsync(db.PlatformCourseVideos.Where(video => video.Provider == name && video.ExternalId == externalId), cancellationToken);
    }

    public async Task<VideoLanguages> LanguagesAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var subtitles = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Vtt != null && caption.Status != PlatformVideoCaptionEntity.Disabled)
            .Select(caption => caption.Language).ToListAsync(cancellationToken);
        // a dub counts once it has sound
        var dubs = await db.PlatformVideoDubs.AsNoTracking().Where(dub => dub.VideoId == videoId && dub.Speaker != null)
            .OrderBy(dub => dub.Language).Select(dub => dub.Language).ToListAsync(cancellationToken);
        return new VideoLanguages(subtitles, dubs);
    }

    private static Task<PlayableVideo?> OneAsync(IQueryable<PlatformCourseVideoEntity> videos, CancellationToken cancellationToken) =>
        videos.AsNoTracking()
            .Select(video => new PlayableVideo(video.Id, video.Status == nameof(PlatformVideoStatus.Ready), video.ContentType,
                video.DurationMilliseconds, video.HasSd480, video.HasFhd1080))
            .SingleOrDefaultAsync(cancellationToken);
}
