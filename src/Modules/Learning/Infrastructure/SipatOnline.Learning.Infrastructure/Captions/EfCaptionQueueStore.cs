using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles queue read from PostgreSQL; which one goes first is <see cref="CaptionQueue"/>'s.</summary>
public sealed class EfCaptionQueueStore(PlatformDbContext db) : ICaptionQueueStore
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    public Task<bool> IsPausedAsync(CancellationToken cancellationToken) =>
        db.CaptionQueueStates.AsNoTracking().AnyAsync(state => state.Id == CaptionQueueStateEntity.SingleId && state.Paused, cancellationToken);

    public async Task SetPausedAsync(bool paused, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var state = await db.CaptionQueueStates.SingleOrDefaultAsync(item => item.Id == CaptionQueueStateEntity.SingleId, cancellationToken);
        if (state is null)
        {
            state = new CaptionQueueStateEntity();
            db.CaptionQueueStates.Add(state);
        }

        state.Paused = paused;
        state.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<CaptionJob?> NextTranslationAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var queued = CaptionStatus.Queued;
        var failed = CaptionStatus.Failed;
        var ready = CaptionStatus.Ready;
        var translation = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language != language
                && (caption.Status == queued || (caption.Status == failed && caption.Attempts < maximumAttempts && caption.UpdatedAt < retryBefore)))
            .Where(caption => db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == language && source.Status == ready && source.Vtt != null))
            .OrderBy(caption => caption.UpdatedAt)
            .Select(caption => new { caption.VideoId, caption.Language })
            .FirstOrDefaultAsync(cancellationToken);
        return translation is null ? null : new CaptionJob(translation.VideoId, translation.Language);
    }

    public Task<Guid?> NextAskedAsync(CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var queued = CaptionStatus.Queued;
        return db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == language && caption.Status == queued)
            .OrderBy(caption => caption.UpdatedAt)
            .Select(caption => (Guid?)caption.VideoId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Guid?> NextUncaptionedAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var failed = CaptionStatus.Failed;
        return db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo)
            .Where(video => !db.PlatformVideoCaptions.Any(caption => caption.VideoId == video.Id && caption.Language == language &&
                !(caption.Status == failed && caption.Attempts < maximumAttempts && caption.UpdatedAt < retryBefore)))
            .OrderByDescending(video => video.CreatedAt)
            .Select(video => (Guid?)video.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FrontJob?> FrontAsync(CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var queued = CaptionStatus.Queued;
        var ready = CaptionStatus.Ready;
        var next = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Status == queued && caption.PrioritizedAt != null && caption.PrioritizedAt >= caption.UpdatedAt)
            .Where(caption => caption.Language == language || db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == language && source.Status == ready && source.Vtt != null))
            .OrderBy(caption => caption.PrioritizedAt)
            .Select(caption => new { caption.VideoId, caption.Language, caption.PrioritizedAt })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new FrontJob(new CaptionJob(next.VideoId, next.Language), next.PrioritizedAt!.Value);
    }

    public async Task<IReadOnlyList<Guid>> WithoutTranslationAsync(string language, CancellationToken cancellationToken)
    {
        var portuguese = CaptionLanguages.Portuguese;
        var ready = CaptionStatus.Ready;
        var failed = CaptionStatus.Failed;
        return await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == portuguese && caption.Status == ready && caption.Vtt != null)
            .Where(caption => !db.PlatformVideoCaptions.Any(other =>
                other.VideoId == caption.VideoId && other.Language == language && other.Status != failed))
            .Select(caption => caption.VideoId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken)
    {
        var signs = CaptionLanguages.SignLanguage;
        var portuguese = CaptionLanguages.Portuguese;
        var ready = CaptionStatus.Ready;
        var wordByWord = VLibrasGlossTranslator.WordByWord;
        return await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == signs && caption.Status == ready && caption.Engine == wordByWord && !caption.Revised)
            .Where(caption => db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == portuguese && source.Status == ready && source.Vtt != null))
            .Select(caption => caption.VideoId)
            .ToListAsync(cancellationToken);
    }
}
