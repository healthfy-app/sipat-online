using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>The dubs waiting in PostgreSQL, read without being followed.</summary>
public sealed class EfDubQueueStore(PlatformDbContext db) : IDubQueueStore
{
    public async Task<CaptionJob?> NextAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        var queued = DubStatus.Queued;
        var failed = DubStatus.Failed;
        var next = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.Status == queued || (dub.Status == failed && dub.Attempts < maximumAttempts && dub.UpdatedAt < retryBefore))
            .OrderBy(dub => dub.UpdatedAt)
            .Select(dub => new { dub.VideoId, dub.Language })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new CaptionJob(next.VideoId, next.Language);
    }

    public async Task<FrontJob?> FrontAsync(CancellationToken cancellationToken)
    {
        var queued = DubStatus.Queued;
        var next = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.Status == queued && dub.PrioritizedAt != null && dub.PrioritizedAt >= dub.UpdatedAt)
            .OrderBy(dub => dub.PrioritizedAt)
            .Select(dub => new { dub.VideoId, dub.Language, dub.PrioritizedAt })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new FrontJob(new CaptionJob(next.VideoId, next.Language), next.PrioritizedAt!.Value);
    }
}
