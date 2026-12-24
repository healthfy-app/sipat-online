using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class ConversionQueueTests
{
    private static readonly DateTimeOffset Night = new(2026, 12, 22, 5, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2026-12-22T03:59:00Z", false)]
    [InlineData("2026-12-22T04:00:00Z", true)]
    [InlineData("2026-12-22T07:59:00Z", true)]
    [InlineData("2026-12-22T08:00:00Z", false)]
    [InlineData("2026-12-22T17:00:00Z", false)]
    public void The_night_is_from_1h_to_5h_of_Brasilia(string moment, bool night) =>
        Assert.Equal(night, ConversionQueue.IsNight(DateTimeOffset.Parse(moment, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public async Task At_night_one_video_is_queued_at_a_time_and_each_only_once()
    {
        var world = new World(Night);
        HashSet<Guid> tried = [];

        Assert.True(await world.Queue.EnqueueOneMissingSd480Async(tried, default));
        Assert.Equal([world.Videos[0]], world.Queued);
        Assert.True(await world.Queue.EnqueueOneMissingSd480Async(tried, default));
        Assert.Equal(world.Videos, world.Queued);
        Assert.False(await world.Queue.EnqueueOneMissingSd480Async(tried, default));
        // one that failed lately is not asked for again
        Assert.Equal(Night.AddDays(-ConversionQueue.DaysBeforeRetrying), world.ExceptFailedSince);
    }

    [Fact]
    public async Task By_day_nothing_is_queued()
    {
        var world = new World(Night.AddHours(3));
        Assert.False(await world.Queue.EnqueueOneMissingSd480Async(new HashSet<Guid>(), default));
        Assert.Empty(world.Queued);
    }

    [Fact]
    public async Task A_video_the_storage_refuses_does_not_hold_the_others()
    {
        var world = new World(Night);
        world.Refused.Add(world.Videos[0]);
        HashSet<Guid> tried = [];

        await Assert.ThrowsAsync<IOException>(() => world.Queue.EnqueueOneMissingSd480Async(tried, default));
        Assert.True(await world.Queue.EnqueueOneMissingSd480Async(tried, default));
        Assert.Equal([world.Videos[1]], world.Queued);
    }

    private sealed class World : TimeProvider, IConversionJobs, IVideoSourceStore, IConversionLog
    {
        private readonly DateTimeOffset now;

        public World(DateTimeOffset now)
        {
            this.now = now;
            Queue = new ConversionQueue(this, null!, this, new ConversionSettings(true, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30)), this, this);
        }

        public ConversionQueue Queue { get; }

        public Guid[] Videos { get; } = [Guid.NewGuid(), Guid.NewGuid()];

        public List<Guid> Queued { get; } = [];

        public HashSet<Guid> Refused { get; } = [];

        public DateTimeOffset? ExceptFailedSince { get; private set; }

        public override DateTimeOffset GetUtcNow() => now;

        public Task<IReadOnlyList<Guid>> WithoutSd480Async(DateTimeOffset? exceptFailedSince, CancellationToken cancellationToken)
        {
            ExceptFailedSince = exceptFailedSince;
            return Task.FromResult<IReadOnlyList<Guid>>(Videos);
        }

        public Task EnqueueAsync(Guid videoId, DateTimeOffset at, CancellationToken cancellationToken)
        {
            Queued.Add(videoId);
            return Task.CompletedTask;
        }

        public Task<bool> CopyFromRenditionAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) =>
            Refused.Contains(videoId) ? Task.FromException<bool>(new IOException()) : Task.FromResult(true);

        public Task<ClaimedConversionJob?> ClaimNextAsync(DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<ClaimedConversionJob>> AbandonedAsync(DateTimeOffset now, int minimumAttempts, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> RequeueAbandonedAsync(DateTimeOffset now, int maximumAttempts, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> FailAsync(Guid jobId, string error, DateTimeOffset at, JobFence fence, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> FinishAsync(Guid jobId, DateTimeOffset at, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task ReturnAsync(Guid jobId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<StoredPlatformVideo>> SaveAsync(Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<string?> GetLocalCopyAsync(Guid videoId, string jobFolder, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void FailureNotRecorded(Guid videoId) => throw new NotSupportedException();

        public void FailureNotSaved(Guid videoId, Exception exception) => throw new NotSupportedException();

        public void SourceKept(Guid videoId, Exception exception) => throw new NotSupportedException();

        public void NotQueued(Guid videoId) => throw new NotSupportedException();
    }
}
