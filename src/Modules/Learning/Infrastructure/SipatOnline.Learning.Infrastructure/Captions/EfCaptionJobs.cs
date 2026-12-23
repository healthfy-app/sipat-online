using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// The subtitles rows in PostgreSQL. What was found or added is followed until <see cref="SaveAsync"/>, which writes its
/// changes back to the tracked rows; only what changed is updated.
/// </summary>
public sealed class EfCaptionJobs(PlatformDbContext db) : ICaptionJobs
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    private readonly Dictionary<(Guid VideoId, string Language), (VideoCaption Caption, PlatformVideoCaptionEntity Row)> followed = [];

    public async Task<VideoCaption?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (followed.TryGetValue((videoId, language), out var known))
        {
            return known.Caption;
        }

        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        return row is null ? null : Follow(row);
    }

    public async Task<IReadOnlyDictionary<Guid, VideoCaption>> FindManyAsync(
        IReadOnlyCollection<Guid> videoIds, string language, CancellationToken cancellationToken)
    {
        var unread = videoIds.Where(id => !followed.ContainsKey((id, language))).ToArray();
        if (unread.Length > 0)
        {
            var rows = await db.PlatformVideoCaptions
                .Where(caption => unread.Contains(caption.VideoId) && caption.Language == language)
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                Follow(row);
            }
        }

        return videoIds.Distinct().Where(id => followed.ContainsKey((id, language))).ToDictionary(id => id, id => followed[(id, language)].Caption);
    }

    private VideoCaption Follow(PlatformVideoCaptionEntity row)
    {
        var found = new VideoCaption(row.VideoId, row.Language)
        {
            Status = row.Status,
            Vtt = row.Vtt,
            Error = row.Error,
            Attempts = row.Attempts,
            Engine = row.Engine,
            Revised = row.Revised,
            UpdatedAt = row.UpdatedAt,
            PrioritizedAt = row.PrioritizedAt
        };
        followed[(row.VideoId, row.Language)] = (found, row);
        return found;
    }

    public void Add(VideoCaption caption)
    {
        var row = new PlatformVideoCaptionEntity { VideoId = caption.VideoId, Language = caption.Language };
        db.PlatformVideoCaptions.Add(row);
        followed[(caption.VideoId, caption.Language)] = (caption, row);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        foreach (var (caption, row) in followed.Values)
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

        await db.SaveChangesAsync(cancellationToken);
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
}
