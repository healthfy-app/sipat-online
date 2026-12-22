namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// The conversion queue, shared by every instance. A job is claimed by one instance and every later write is fenced
/// (<see cref="JobFence"/>): a job another worker took over is never written by this one.
/// </summary>
public interface IConversionJobs
{
    /// <summary>
    /// Takes the oldest pending job for this instance until <paramref name="leaseUntil"/>, counting one more attempt:
    /// two workers never get the same one. Null when nothing is pending.
    /// </summary>
    Task<ClaimedConversionJob?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken);

    /// <summary>
    /// Jobs left "Running" by a worker that stopped renewing them (no lease, or one expired before <paramref name="now"/>)
    /// that already had <paramref name="minimumAttempts"/> attempts or more.
    /// </summary>
    Task<IReadOnlyList<ClaimedConversionJob>> AbandonedAsync(DateTimeOffset now, int minimumAttempts, CancellationToken cancellationToken);

    /// <summary>The abandoned jobs with fewer than <paramref name="maximumAttempts"/> attempts go back to the queue; how many.</summary>
    Task<int> RequeueAbandonedAsync(DateTimeOffset now, int maximumAttempts, CancellationToken cancellationToken);

    /// <summary>Fails the job while <paramref name="fence"/> holds; false when it no longer did.</summary>
    Task<bool> FailAsync(Guid jobId, string error, DateTimeOffset at, JobFence fence, CancellationToken cancellationToken);

    /// <summary>Marks the job done while it is still this instance's; false when it no longer was.</summary>
    Task<bool> FinishAsync(Guid jobId, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>A run cut short by a shutdown goes back to the queue without counting as an attempt (only while still this instance's).</summary>
    Task ReturnAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>Ready videos of ours still without their 480p, with no job waiting or running, oldest first; without the ones that failed from
    /// <paramref name="exceptFailedSince"/> on, when it is given.</summary>
    Task<IReadOnlyList<Guid>> WithoutSd480Async(DateTimeOffset? exceptFailedSince, CancellationToken cancellationToken);

    /// <summary>A new job for the video, kept now.</summary>
    Task EnqueueAsync(Guid videoId, DateTimeOffset at, CancellationToken cancellationToken);
}
