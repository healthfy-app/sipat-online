using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles in PostgreSQL.</summary>
public sealed class EfCaptionJobs(PlatformDbContext db) : ICaptionJobs
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    private readonly FollowedRows<PlatformVideoCaptionEntity, VideoCaption> followed = new(Read, Write);

    public async Task<VideoCaption?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (followed.Find(videoId, language) is { } known) return known;

        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        return row is null ? null : followed.Follow(videoId, language, row);
    }

    public async Task<IReadOnlyDictionary<Guid, VideoCaption>> FindManyAsync(
        IReadOnlyCollection<Guid> videoIds, string language, CancellationToken cancellationToken)
    {
        var unread = videoIds.Where(id => followed.Find(id, language) is null).ToArray();
        if (unread.Length > 0)
        {
            var rows = await db.PlatformVideoCaptions
                .Where(caption => unread.Contains(caption.VideoId) && caption.Language == language)
                .ToListAsync(cancellationToken);
            foreach (var row in rows) followed.Follow(row.VideoId, language, row);
        }

        var found = new Dictionary<Guid, VideoCaption>();
        foreach (var id in videoIds)
        {
            if (followed.Find(id, language) is { } caption) found[id] = caption;
        }

        return found;
    }

    public void Add(VideoCaption caption)
    {
        var row = new PlatformVideoCaptionEntity { VideoId = caption.VideoId, Language = caption.Language };
        db.PlatformVideoCaptions.Add(row);
        followed.Follow(caption.VideoId, caption.Language, caption, row);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        followed.WriteBack();
        return db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsReadyVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos.AnyAsync(
            video => video.Id == videoId && video.Provider == SipatProvider && video.Status == ReadyVideo, cancellationToken);

    public Task<bool> IsOwnVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos.AnyAsync(video => video.Id == videoId && video.Provider == SipatProvider, cancellationToken);

    public Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos.AnyAsync(video => video.Id == videoId, cancellationToken);

    public Task<bool> HasReadyPortugueseAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var portuguese = CaptionLanguages.Portuguese;
        var ready = CaptionStatus.Ready;
        return db.PlatformVideoCaptions.AnyAsync(
            caption => caption.VideoId == videoId && caption.Language == portuguese && caption.Status == ready && caption.Vtt != null,
            cancellationToken);
    }

    private static VideoCaption Read(PlatformVideoCaptionEntity row) => VideoCaption.Kept(row.VideoId, row.Language, new KeptCaption(
        row.Status, row.Vtt, row.Error, row.Attempts, row.Engine, row.Revised, row.UpdatedAt, row.PrioritizedAt));

    private static void Write(VideoCaption caption, PlatformVideoCaptionEntity row)
    {
        row.Status = caption.Status;
        row.Vtt = caption.Vtt;
        row.Error = caption.Error;
        row.Attempts = caption.Attempts;
        row.Engine = caption.Engine;
        row.Revised = caption.Revised;
        row.UpdatedAt = caption.UpdatedAt;
        row.PrioritizedAt = caption.PrioritizedAt;
    }
}
