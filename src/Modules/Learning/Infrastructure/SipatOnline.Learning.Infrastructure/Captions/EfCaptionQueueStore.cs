using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles queue read from PostgreSQL; which one goes first is <see cref="CaptionQueue"/>'s.</summary>
public sealed class EfCaptionQueueStore(PlatformDbContext db) : ICaptionQueueStore
{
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
        var portuguese = db.PlatformVideoCaptions.ReadyPortuguese();
        var again = db.PlatformVideoCaptions.ToTryAgain(retryBefore, maximumAttempts);
        var translation = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language != language
                && (caption.Status == queued || again.Any(failed => failed.VideoId == caption.VideoId && failed.Language == caption.Language)))
            .Where(caption => portuguese.Any(source => source.VideoId == caption.VideoId))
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
        var captions = db.PlatformVideoCaptions.Where(caption => caption.Language == language);
        var again = captions.ToTryAgain(retryBefore, maximumAttempts);
        return db.PlatformCourseVideos.AsNoTracking().OursAndReady()
            .Where(video => !captions.Any(caption => caption.VideoId == video.Id) || again.Any(caption => caption.VideoId == video.Id))
            .OrderByDescending(video => video.CreatedAt)
            .Select(video => (Guid?)video.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FrontJob?> FrontAsync(CancellationToken cancellationToken)
    {
        var language = CaptionLanguages.Portuguese;
        var queued = CaptionStatus.Queued;
        var portuguese = db.PlatformVideoCaptions.ReadyPortuguese();
        var next = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Status == queued && caption.PrioritizedAt != null && caption.PrioritizedAt >= caption.UpdatedAt)
            .Where(caption => caption.Language == language || portuguese.Any(source => source.VideoId == caption.VideoId))
            .OrderBy(caption => caption.PrioritizedAt)
            .Select(caption => new { caption.VideoId, caption.Language, caption.PrioritizedAt })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new FrontJob(new CaptionJob(next.VideoId, next.Language), next.PrioritizedAt!.Value);
    }

    public async Task<IReadOnlyList<Guid>> WithoutTranslationAsync(string language, CancellationToken cancellationToken)
    {
        var failed = CaptionStatus.Failed;
        return await db.PlatformVideoCaptions.AsNoTracking().ReadyPortuguese()
            .Where(caption => !db.PlatformVideoCaptions.Any(other =>
                other.VideoId == caption.VideoId && other.Language == language && other.Status != failed))
            .Select(caption => caption.VideoId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken)
    {
        var signs = CaptionLanguages.SignLanguage;
        var ready = CaptionStatus.Ready;
        var portuguese = db.PlatformVideoCaptions.ReadyPortuguese();
        var wordByWord = VLibrasGlossTranslator.WordByWord;
        return await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == signs && caption.Status == ready && caption.Engine == wordByWord && !caption.Revised)
            .Where(caption => portuguese.Any(source => source.VideoId == caption.VideoId))
            .Select(caption => caption.VideoId)
            .ToListAsync(cancellationToken);
    }
}
