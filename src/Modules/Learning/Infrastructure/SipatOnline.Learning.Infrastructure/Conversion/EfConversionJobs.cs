using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>
/// <c>learning."VideoConversionJobs"</c>: a job is claimed by one statement with <c>FOR UPDATE SKIP LOCKED</c>, and every
/// later write is fenced by <c>LeasedBy</c> (this instance) or by the expired lease.
/// </summary>
public sealed class EfConversionJobs(PlatformDbContext db, VideoConversionInstance instance) : IConversionJobs
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    public async Task<ClaimedConversionJob?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<ClaimRow>(
                $"""
                UPDATE learning."VideoConversionJobs" AS job
                SET "Status" = {VideoConversionJobEntity.Running},
                    "Attempts" = job."Attempts" + 1,
                    "StartedAt" = {now},
                    "LeaseUntil" = {leaseUntil},
                    "LeasedBy" = {instance.Id},
                    "FinishedAt" = NULL,
                    "Error" = NULL
                WHERE job."Id" = (
                    SELECT next."Id"
                    FROM learning."VideoConversionJobs" AS next
                    WHERE next."Status" = {VideoConversionJobEntity.Pending}
                    ORDER BY next."CreatedAt", next."Id"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED)
                RETURNING job."Id" AS "JobId", job."VideoId", job."Attempts"
                """)
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault() is { } row ? new ClaimedConversionJob(row.JobId, row.VideoId, row.Attempts) : null;
    }

    public async Task<IReadOnlyList<ClaimedConversionJob>> AbandonedAsync(DateTimeOffset now, int minimumAttempts, CancellationToken cancellationToken) =>
        await db.VideoConversionJobs.AsNoTracking()
            .Where(Abandoned(now))
            .Where(job => job.Attempts >= minimumAttempts)
            .Select(job => new ClaimedConversionJob(job.Id, job.VideoId, job.Attempts))
            .ToListAsync(cancellationToken);

    public Task<int> RequeueAbandonedAsync(DateTimeOffset now, int maximumAttempts, CancellationToken cancellationToken) =>
        db.VideoConversionJobs
            .Where(Abandoned(now))
            .Where(job => job.Attempts < maximumAttempts)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(job => job.Status, VideoConversionJobEntity.Pending)
                .SetProperty(job => job.StartedAt, (DateTimeOffset?)null)
                .SetProperty(job => job.LeaseUntil, (DateTimeOffset?)null)
                .SetProperty(job => job.LeasedBy, (string?)null), cancellationToken);

    public async Task<bool> FailAsync(Guid jobId, string error, DateTimeOffset at, JobFence fence, CancellationToken cancellationToken) =>
        await db.VideoConversionJobs
            .Where(job => job.Id == jobId)
            .Where(fence.LeaseExpiredBefore is { } now ? Abandoned(now) : Owned(jobId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(job => job.Status, VideoConversionJobEntity.Failed)
                .SetProperty(job => job.Error, error)
                .SetProperty(job => job.FinishedAt, at), cancellationToken) > 0;

    public async Task<bool> FinishAsync(Guid jobId, DateTimeOffset at, CancellationToken cancellationToken) =>
        await db.VideoConversionJobs
            .Where(Owned(jobId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entity => entity.Status, VideoConversionJobEntity.Done)
                .SetProperty(entity => entity.FinishedAt, at), cancellationToken) > 0;

    public Task ReturnAsync(Guid jobId, CancellationToken cancellationToken) =>
        db.VideoConversionJobs
            .Where(Owned(jobId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(job => job.Status, VideoConversionJobEntity.Pending)
                .SetProperty(job => job.Attempts, job => job.Attempts - 1)
                .SetProperty(job => job.StartedAt, (DateTimeOffset?)null)
                .SetProperty(job => job.LeaseUntil, (DateTimeOffset?)null)
                .SetProperty(job => job.LeasedBy, (string?)null), cancellationToken);

    public async Task<IReadOnlyList<Guid>> WithoutSd480Async(DateTimeOffset? exceptFailedSince, CancellationToken cancellationToken)
    {
        var queued = db.VideoConversionJobs
            .Where(job => job.Status == VideoConversionJobEntity.Pending || job.Status == VideoConversionJobEntity.Running
                || (exceptFailedSince != null && job.Status == VideoConversionJobEntity.Failed && job.FinishedAt >= exceptFailedSince))
            .Select(job => job.VideoId);
        return await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo && !video.HasSd480 && !queued.Contains(video.Id))
            .OrderBy(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .Select(video => video.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task EnqueueAsync(Guid videoId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        db.VideoConversionJobs.Add(new VideoConversionJobEntity
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            Status = VideoConversionJobEntity.Pending,
            CreatedAt = at
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Left "Running" by a worker that stopped renewing it; rows from before leases existed have none.</summary>
    private static Expression<Func<VideoConversionJobEntity, bool>> Abandoned(DateTimeOffset now) =>
        job => job.Status == VideoConversionJobEntity.Running && (job.LeaseUntil == null || job.LeaseUntil < now);

    /// <summary>The job is still "Running" and still this instance's: the fence on every write after the claim.</summary>
    private Expression<Func<VideoConversionJobEntity, bool>> Owned(Guid jobId)
    {
        var me = instance.Id;
        return job => job.Id == jobId && job.Status == VideoConversionJobEntity.Running && job.LeasedBy == me;
    }

    private sealed class ClaimRow
    {
        public Guid JobId { get; init; }

        public Guid VideoId { get; init; }

        public int Attempts { get; init; }
    }
}
