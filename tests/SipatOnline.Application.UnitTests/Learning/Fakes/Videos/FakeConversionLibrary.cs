using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The queue of the conversion, the videos it works for and their originals in memory. What is written goes to the journal.</summary>
internal sealed class FakeConversionLibrary(List<string> journal) : IConversionJobs, IConvertedVideos, IVideoSourceStore
{
    /// <summary>The videos there are, and whether each one is online already.</summary>
    public Dictionary<Guid, bool> Videos { get; } = [];

    /// <summary>The videos online without a 480p, the oldest first.</summary>
    public List<Guid> WithoutSd480 { get; } = [];

    /// <summary>The videos whose file is not in the storage.</summary>
    public HashSet<Guid> WithoutFile { get; } = [];

    public Queue<ClaimedConversionJob> Waiting { get; } = [];

    /// <summary>The videos whose conversion was recorded, in order.</summary>
    public List<Guid> Done { get; } = [];

    /// <summary>What the last upload became.</summary>
    public ConvertedVideo? Converted { get; private set; }

    /// <summary>Why the job failed, as it keeps it; null while it did not.</summary>
    public string? JobError { get; private set; }

    /// <summary>Why the video failed, as whoever sent it reads; null while it did not.</summary>
    public string? VideoError { get; private set; }

    /// <summary>Another worker owns the job by the time it is recorded.</summary>
    public bool TakenOver { get; set; }

    /// <summary>The queue cannot be written.</summary>
    public bool OutOfReach { get; set; }

    /// <summary>The originals cannot be removed.</summary>
    public bool KeepsOriginals { get; set; }

    public Task<ClaimedConversionJob?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken) =>
        Task.FromResult(Waiting.TryDequeue(out var job) ? job : null);

    public Task EnqueueAsync(Guid videoId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        Waiting.Enqueue(new ClaimedConversionJob(Guid.NewGuid(), videoId, Attempts: 1));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> WithoutSd480Async(DateTimeOffset? exceptFailedSince, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>([.. WithoutSd480.Except(Waiting.Select(job => job.VideoId))]);

    public Task<bool> CopyFromRenditionAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) =>
        Task.FromResult(!WithoutFile.Contains(videoId));

    public Task<bool> FinishAsync(Guid jobId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (!TakenOver) journal.Add("job:done");
        return Task.FromResult(!TakenOver);
    }

    public Task<bool?> IsReadyAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult<bool?>(Videos.TryGetValue(videoId, out var online) ? online : null);

    public Task<bool> AddSd480Async(Guid videoId, CancellationToken cancellationToken)
    {
        WithoutSd480.Remove(videoId);
        return RecordAsync(videoId, "video:480p");
    }

    public Task<bool> MarkConvertedAsync(Guid videoId, ConvertedVideo video, CancellationToken cancellationToken)
    {
        Converted = video;
        return RecordAsync(videoId, "video:ready");
    }

    public Task SetPosterIfNoneAsync(Guid videoId, byte[] poster, DateTimeOffset at, CancellationToken cancellationToken)
    {
        journal.Add("video:picture");
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (KeepsOriginals) throw new IOException();
        journal.Add("source:delete");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ClaimedConversionJob>> AbandonedAsync(DateTimeOffset now, int minimumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<int> RequeueAbandonedAsync(DateTimeOffset now, int maximumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> FailAsync(Guid jobId, string error, DateTimeOffset at, JobFence fence, CancellationToken cancellationToken)
    {
        if (OutOfReach) throw new TimeoutException();
        if (TakenOver) return Task.FromResult(false);
        journal.Add("job:failed");
        JobError = error;
        return Task.FromResult(true);
    }

    public Task ReturnAsync(Guid jobId, CancellationToken cancellationToken)
    {
        if (OutOfReach) throw new TimeoutException();
        journal.Add("job:returned");
        return Task.CompletedTask;
    }

    public Task FailUploadAsync(Guid videoId, string error, CancellationToken cancellationToken)
    {
        journal.Add("video:failed");
        VideoError = error;
        return Task.CompletedTask;
    }

    public Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<string?> GetLocalCopyAsync(Guid videoId, string jobFolder, CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>False when the video was deleted meanwhile.</summary>
    private Task<bool> RecordAsync(Guid videoId, string step)
    {
        if (!Videos.ContainsKey(videoId)) return Task.FromResult(false);
        journal.Add(step);
        Done.Add(videoId);
        return Task.FromResult(true);
    }
}
