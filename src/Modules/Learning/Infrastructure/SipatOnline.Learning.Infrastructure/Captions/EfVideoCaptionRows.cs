using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles and the dubs as the database has them.</summary>
public sealed class EfVideoCaptionRows(PlatformDbContext db) : IVideoCaptionRows
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    private IQueryable<PlatformCourseVideoEntity> Library =>
        db.PlatformCourseVideos.AsNoTracking().Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo);

    public Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken)
    {
        var disabled = CaptionStatus.Disabled;
        return db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null
                && (includeDisabled || caption.Status != disabled))
            .Select(caption => caption.Vtt)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CaptionRow>> OfVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId)
            .OrderBy(caption => caption.Language)
            .Select(caption => new CaptionRow(
                caption.Language, caption.Status, caption.Vtt != null, caption.Error, caption.UpdatedAt, caption.Revised, caption.Engine))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DubRow>> DubsOfVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.VideoId == videoId)
            .OrderBy(dub => dub.Language)
            .Select(dub => new DubRow(dub.Language, dub.Status, dub.Error, dub.Speaker, dub.Voice))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LibraryCaptionRow>> LibraryAsync(CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        return await (from video in Library
                      join caption in db.PlatformVideoCaptions.AsNoTracking().Where(caption => caption.Language == language)
                          on video.Id equals caption.VideoId into captions
                      from caption in captions.DefaultIfEmpty()
                      select new LibraryCaptionRow(
                          video.Id,
                          video.Title,
                          video.DurationMilliseconds,
                          caption == null ? null : caption.Status,
                          caption == null ? null : caption.Error,
                          caption == null ? 0 : caption.Attempts,
                          caption == null ? null : caption.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<CaptionCounts> CountsAsync(CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var queued = CaptionStatus.Queued;
        var videos = await Library.CountAsync(cancellationToken);
        var asked = await db.PlatformVideoCaptions.AsNoTracking()
            .CountAsync(caption => caption.Language == language && caption.Status == queued, cancellationToken);
        var library = Library;
        var byStatus = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => library.Any(video => video.Id == caption.VideoId))
            .GroupBy(caption => new { caption.Language, caption.Status })
            .Select(group => new CaptionCount(group.Key.Language, group.Key.Status, group.Count()))
            .ToListAsync(cancellationToken);
        return new CaptionCounts(videos, asked, byStatus);
    }

    public Task<string?> TitleAsync(Guid videoId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Id == videoId).Select(video => (string?)video.Title).SingleOrDefaultAsync(cancellationToken);
}
