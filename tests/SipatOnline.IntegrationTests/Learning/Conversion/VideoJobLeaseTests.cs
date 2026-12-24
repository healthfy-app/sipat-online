using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Infrastructure.Conversion;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// A job is claimed once, goes back to the queue only when its lease expired, and fails when it is out of attempts.
/// </summary>
public sealed class VideoJobLeaseTests : VideoJobScene
{
    [DockerFact]
    public async Task Parallel_claims_never_take_the_same_job()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        await InsertJobs(factory, Enumerable.Range(0, 20).Select(index => PendingJob(DateTimeOffset.UtcNow.AddSeconds(index))));

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loops = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var queue = scope.ServiceProvider.GetRequiredService<ConversionQueue>();
            var claimed = new List<Guid>();
            await start.Task;
            while (await queue.ClaimNextAsync(CancellationToken.None) is { } job)
            {
                claimed.Add(job.JobId);
            }

            return claimed;
        })).ToList();
        start.SetResult();
        var claims = (await Task.WhenAll(loops)).SelectMany(ids => ids).ToList();

        Assert.Equal(20, claims.Count);
        Assert.Equal(20, claims.Distinct().Count());
        var rows = await Jobs(factory);
        Assert.All(rows, row =>
        {
            Assert.Equal(VideoConversionJobEntity.Running, row.Status);
            Assert.Equal(1, row.Attempts);
            Assert.NotNull(row.LeasedBy);
            Assert.NotNull(row.LeaseUntil);
            Assert.NotNull(row.StartedAt);
        });
    }

    [DockerFact]
    public async Task A_running_job_with_a_live_lease_is_not_requeued()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        var job = RunningJob(attempts: 1, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(5));
        await InsertJobs(factory, [job]);

        Assert.Equal(0, await Requeue(factory));

        var row = (await Jobs(factory)).Single();
        Assert.Equal(VideoConversionJobEntity.Running, row.Status);
        Assert.Equal("someone-else", row.LeasedBy);
    }

    [DockerFact]
    public async Task A_job_whose_lease_expired_is_requeued()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        await InsertJobs(factory, [RunningJob(attempts: 1, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(-1))]);

        Assert.Equal(1, await Requeue(factory));

        var row = (await Jobs(factory)).Single();
        Assert.Equal(VideoConversionJobEntity.Pending, row.Status);
        Assert.Null(row.LeasedBy);
        Assert.Null(row.LeaseUntil);
        Assert.Null(row.StartedAt);
        Assert.Equal(1, row.Attempts);
    }

    [DockerFact]
    public async Task An_expired_job_out_of_attempts_fails_its_video()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        var job = RunningJob(attempts: ConversionQueue.MaximumAttempts, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(-1));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
            {
                Id = job.VideoId,
                Title = "Interrompido",
                ContentType = "video/mp4",
                SizeBytes = 10,
                CreatedAt = DateTimeOffset.UtcNow,
                Status = "Processing"
            });
            db.VideoConversionJobs.Add(job);
            await db.SaveChangesAsync();
        }

        Assert.Equal(0, await Requeue(factory));

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            Assert.Equal(VideoConversionJobEntity.Failed, (await db.VideoConversionJobs.AsNoTracking().SingleAsync()).Status);
            var video = await db.PlatformCourseVideos.AsNoTracking().SingleAsync(item => item.Id == job.VideoId);
            Assert.Equal("Failed", video.Status);
            Assert.Equal("A conversão foi interrompida várias vezes. Envie o vídeo de novo.", video.ProcessingError);
        }
    }

    [DockerFact]
    public async Task Lease_is_renewed_and_reports_a_takeover()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(
            postgres.ConnectionString, leaseDuration: "00:00:02", leaseRenewInterval: "00:00:00.200");
        await InsertJobs(factory, [PendingJob(DateTimeOffset.UtcNow)]);
        ClaimedConversionJob claimed;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            claimed = (await scope.ServiceProvider.GetRequiredService<ConversionQueue>().ClaimNextAsync(CancellationToken.None))!;
            Assert.NotNull(claimed);
        }

        var instance = factory.Services.GetRequiredService<VideoConversionInstance>();
        await using var lease = factory.Services.GetRequiredService<ConversionLeases>().Start(claimed.JobId);

        await Task.Delay(TimeSpan.FromSeconds(1));
        var renewed = (await Jobs(factory)).Single();
        Assert.Equal(instance.Id, renewed.LeasedBy);
        Assert.True(renewed.LeaseUntil > DateTimeOffset.UtcNow.AddSeconds(1), $"lease not renewed: {renewed.LeaseUntil:O}");
        Assert.False(lease.IsLost);

        var lost = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = lease.Lost.Register(() => lost.TrySetResult());
        await TakeOver(factory);

        await lost.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.True(lease.IsLost);
    }

    [DockerFact]
    public async Task An_exhausted_job_that_could_not_be_failed_is_not_requeued_for_another_attempt()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        var job = RunningJob(attempts: ConversionQueue.MaximumAttempts, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(-1));
        await InsertJobs(factory, [job]);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // The database refuses to record the failure, so the sweep finds the exhausted job still Running.
            await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Database.ExecuteSqlRawAsync(
                """
                CREATE FUNCTION learning.refuse_failed_jobs() RETURNS trigger LANGUAGE plpgsql AS '
                BEGIN
                    IF NEW."Status" = ''Failed'' THEN RAISE EXCEPTION ''refused''; END IF;
                    RETURN NEW;
                END';
                CREATE TRIGGER refuse_failed_jobs BEFORE UPDATE ON learning."VideoConversionJobs"
                    FOR EACH ROW EXECUTE FUNCTION learning.refuse_failed_jobs();
                """);
        }

        Assert.Equal(0, await Requeue(factory));

        var row = (await Jobs(factory)).Single();
        Assert.Equal(VideoConversionJobEntity.Running, row.Status);
        Assert.Equal(ConversionQueue.MaximumAttempts, row.Attempts);
        Assert.False(await ConvertNext(factory));
    }

    private static VideoConversionJobEntity PendingJob(DateTimeOffset createdAt) => new()
    {
        Id = Guid.NewGuid(),
        VideoId = Guid.NewGuid(),
        Status = VideoConversionJobEntity.Pending,
        CreatedAt = createdAt
    };

    private static VideoConversionJobEntity RunningJob(int attempts, DateTimeOffset leaseUntil) => new()
    {
        Id = Guid.NewGuid(),
        VideoId = Guid.NewGuid(),
        Status = VideoConversionJobEntity.Running,
        Attempts = attempts,
        CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
        StartedAt = DateTimeOffset.UtcNow.AddMinutes(-10),
        LeaseUntil = leaseUntil,
        LeasedBy = "someone-else"
    };

    private static async Task InsertJobs(WebApplicationFactory<Program> factory, IEnumerable<VideoConversionJobEntity> jobs)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        db.VideoConversionJobs.AddRange(jobs);
        await db.SaveChangesAsync();
    }

    private static async Task<int> Requeue(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ConversionQueue>().RequeueInterruptedAsync(CancellationToken.None);
    }
}
