using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>What the panels and the player read of the subtitles: one video, the file, the library's list and its progress.</summary>
public sealed class VideoCaptionReads(
    PlatformDbContext db,
    ICaptionQueueStore queue,
    VideoCaptionOptions options,
    VideoCaptionActivity activity,
    TimeProvider clock)
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    /// <summary>
    /// The WebVTT of a video in one language, or null while it has none. Subtitles turned off count as none, unless
    /// <paramref name="includeDisabled"/> (the operation downloading the file).
    /// </summary>
    public Task<string?> VttAsync(Guid videoId, string language, CancellationToken cancellationToken, bool includeDisabled = false)
    {
        var disabled = PlatformVideoCaptionEntity.Disabled;
        return db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null
                && (includeDisabled || caption.Status != disabled))
            .Select(caption => caption.Vtt)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Where one video stands: its subtitles (if any), waiting, being made now, or why they failed.</summary>
    public async Task<VideoCaptionState> StateAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var row = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language)
            .Select(caption => new { caption.Status, HasVtt = caption.Vtt != null, caption.Error, caption.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        var now = activity.Current;
        var status = now?.VideoId == videoId && now?.Language == language ? "Running" : row?.Status ?? "None";
        var others = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language != language)
            .OrderBy(caption => caption.Language)
            .Select(caption => new { caption.Language, caption.Status, HasVtt = caption.Vtt != null, caption.Error, caption.Revised, caption.Engine })
            .ToListAsync(cancellationToken);
        var translations = others
            .Select(item => new VideoCaptionTranslation(
                item.Language, CaptionLabels.Of(item.Language),
                now?.VideoId == videoId && now?.Language == item.Language ? "Running" : item.Status,
                item.HasVtt, item.Error, item.Revised, item.Engine))
            .ToList();
        var spoken = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.VideoId == videoId)
            .OrderBy(dub => dub.Language)
            .Select(dub => new { dub.Language, dub.Status, dub.Error, dub.Speaker, dub.Voice })
            .ToListAsync(cancellationToken);
        var dubs = spoken
            .Select(item => new VideoDubState(
                item.Language, CaptionLabels.Of(item.Language),
                now?.VideoId == videoId && now?.Language == VideoDubProcessor.ActivityOf(item.Language) ? "Running" : item.Status,
                item.Speaker != null, item.Error, item.Speaker, PlatformVideoDubEntity.VoiceOf(item.Voice)))
            .ToList();
        return new VideoCaptionState(status, row?.HasVtt ?? false, row?.Error, row?.UpdatedAt, options.Enabled, translations, dubs);
    }

    /// <summary>Every video of the library the queue covers, with where its subtitles stand and why they failed.</summary>
    public async Task<IReadOnlyList<VideoCaptionItem>> ListAsync(CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var rows = await (from video in db.PlatformCourseVideos.AsNoTracking()
                          where video.Provider == SipatProvider && video.Status == ReadyVideo
                          join caption in db.PlatformVideoCaptions.AsNoTracking().Where(caption => caption.Language == language)
                              on video.Id equals caption.VideoId into captions
                          from caption in captions.DefaultIfEmpty()
                          select new
                          {
                              video.Id,
                              video.Title,
                              video.DurationMilliseconds,
                              Status = caption == null ? null : caption.Status,
                              Error = caption == null ? null : caption.Error,
                              Attempts = caption == null ? 0 : caption.Attempts,
                              UpdatedAt = caption == null ? (DateTimeOffset?)null : caption.UpdatedAt
                          })
            .ToListAsync(cancellationToken);
        var running = activity.Current?.VideoId;
        return rows
            .Select(row => new VideoCaptionItem(
                row.Id, row.Title, row.DurationMilliseconds, row.Id == running ? "Running" : row.Status ?? "None",
                row.Error, row.Attempts, row.UpdatedAt))
            .OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<VideoCaptionProgress> ProgressAsync(CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var videos = db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo);
        var total = await videos.CountAsync(cancellationToken);
        var statuses = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == language && videos.Any(video => video.Id == caption.VideoId))
            .GroupBy(caption => caption.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        int Count(string status) => statuses.FirstOrDefault(item => item.Status == status)?.Count ?? 0;
        // subtitles turned off were made all the same: they are not waiting for the queue
        var captioned = Count(PlatformVideoCaptionEntity.Ready) + Count(PlatformVideoCaptionEntity.Disabled);
        var empty = Count(PlatformVideoCaptionEntity.Empty);
        var failed = Count(PlatformVideoCaptionEntity.Failed);

        var now = activity.Current;
        string? title = null;
        if (now is { } running)
        {
            title = await db.PlatformCourseVideos.AsNoTracking()
                .Where(video => video.Id == running.VideoId).Select(video => video.Title).SingleOrDefaultAsync(cancellationToken);
        }

        var queued = PlatformVideoCaptionEntity.Queued;
        var asked = await db.PlatformVideoCaptions.AsNoTracking()
            .CountAsync(caption => caption.Language == language && caption.Status == queued, cancellationToken);

        var others = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language != language && videos.Any(video => video.Id == caption.VideoId))
            .GroupBy(caption => new { caption.Language, caption.Status })
            .Select(group => new { group.Key.Language, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var translations = others.Select(item => item.Language).Union(options.Languages).Order(StringComparer.Ordinal)
            .Select(code =>
            {
                int Of(string status) => others.FirstOrDefault(item => item.Language == code && item.Status == status)?.Count ?? 0;
                return new CaptionTranslationProgress(
                    code, CaptionLabels.Of(code), Of(PlatformVideoCaptionEntity.Ready) + Of(PlatformVideoCaptionEntity.Disabled),
                    Of(PlatformVideoCaptionEntity.Queued), Of(PlatformVideoCaptionEntity.Failed));
            })
            .ToList();

        // Workers AI said "not now": the queue waits for it, and the panel says so and until when
        var held = activity.Held is { } hold && hold.ResumeAt > clock.GetUtcNow() ? hold : ((DateTimeOffset ResumeAt, bool Daily)?)null;
        return new VideoCaptionProgress(
            options.Enabled, options.AutoCaption, await queue.IsPausedAsync(cancellationToken), total, captioned, empty, failed,
            Math.Max(0, total - captioned - empty - failed), asked, now?.VideoId, title, now?.StartedAt,
            now is { } job && job.Language != language ? job.Language : null, translations,
            held?.ResumeAt, held?.Daily ?? false);
    }
}
