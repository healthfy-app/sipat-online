using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// A conversion cut by a restart or a shutdown is taken up again, and a corrupt file is marked as failed without
/// holding the others.
/// </summary>
public sealed class VideoConversionRecoveryApiTests : VideoConversionScene
{
    [DockerFfmpegFact]
    public async Task Resumes_a_job_left_running_by_a_restart()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var videoId = (await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo("restart.mp4", seconds: 2)), "Reinício"))
            .GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // The API was killed while ffmpeg was running: the row says Running, nobody is converting.
            await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs
                .ExecuteUpdateAsync(update => update
                    .SetProperty(job => job.Status, "Running")
                    .SetProperty(job => job.Attempts, 1)
                    .SetProperty(job => job.StartedAt, DateTimeOffset.UtcNow));
        }

        Assert.False(await ConvertNext(factory));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<ConversionQueue>()
                .RequeueInterruptedAsync(CancellationToken.None));
        }

        Assert.True(await ConvertNext(factory));
        var ready = await LibraryVideo(client, videoId);
        Assert.Equal("Ready", ready.GetProperty("status").GetString());
        // A 720-line original gives no 1080p: it would be the same picture enlarged.
        Assert.False(ready.GetProperty("hasFhd1080").GetBoolean());
        Assert.True(ready.GetProperty("hasSd480").GetBoolean());
        await using var fhd = await factory.Services.GetRequiredService<IPlatformCourseVideoStorage>()
            .OpenReadAsync(videoId, VideoRendition.Fhd1080, default);
        Assert.Null(fhd);
    }

    [DockerFfmpegFact]
    public async Task Requeues_a_conversion_cancelled_by_a_graceful_shutdown()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        var connectionString = postgres.ConnectionString;
        var source = await GenerateVideo("long.mp4", seconds: 40);
        Guid videoId;
        var first = await StartFactory(connectionString, runInBackground: true);
        try
        {
            using var client = await OperatorClient(first);
            videoId = (await Upload(client, await File.ReadAllBytesAsync(source), "Longo")).GetProperty("id").GetGuid();
            var watch = Stopwatch.StartNew();
            while (await JobStatus(first) != "Running")
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), "the worker never started the conversion");
                await Task.Delay(50);
            }
        }
        finally
        {
            // Stops the host the way a deploy does: the worker is cancelled mid-conversion.
            await first.DisposeAsync();
        }

        await using var restarted = await StartFactory(connectionString);
        await using (var scope = restarted.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var job = await db.VideoConversionJobs.AsNoTracking().SingleAsync();
            Assert.Equal("Pending", job.Status);
            Assert.Null(job.Error);
            Assert.Equal(0, job.Attempts);
            var video = await db.PlatformCourseVideos.AsNoTracking().SingleAsync(item => item.Id == videoId);
            Assert.Equal("Processing", video.Status);
            Assert.Null(video.ProcessingError);
        }

        Assert.True(File.Exists(Path.Combine(SourceFolder(videoId), $"{videoId:N}.video")));
        Assert.False(File.Exists(Path.Combine(SourceFolder(videoId), "720p.mp4")));
        await using (var scope = restarted.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ConversionQueue>().RequeueInterruptedAsync(CancellationToken.None);
        }

        Assert.True(await ConvertNext(restarted));
        using var operatorClient = await OperatorClient(restarted);
        var ready = await LibraryVideo(operatorClient, videoId);
        Assert.Equal("Ready", ready.GetProperty("status").GetString());
        Assert.True(ready.GetProperty("hasSd480").GetBoolean());
        Assert.InRange(ready.GetProperty("durationMilliseconds").GetInt64(), 39_500, 40_500);
    }

    [DockerFfmpegFact]
    public async Task Marks_a_corrupt_upload_as_failed_and_moves_on()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var corrupt = new byte[64 * 1024];
        System.Security.Cryptography.RandomNumberGenerator.Fill(corrupt);
        TinyMp4.AsSpan(0, 12).CopyTo(corrupt);
        var corruptId = (await Upload(client, corrupt, "Corrompido")).GetProperty("id").GetGuid();
        var goodId = (await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo("good.mp4", seconds: 2)), "Bom"))
            .GetProperty("id").GetGuid();

        Assert.True(await ConvertNext(factory));
        Assert.True(await ConvertNext(factory));
        Assert.False(await ConvertNext(factory));

        var failed = await LibraryVideo(client, corruptId);
        Assert.Equal("Failed", failed.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(failed.GetProperty("processingError").GetString()));
        Assert.True(failed.GetProperty("processingError").GetString()!.Length <= 500);
        Assert.Equal("Ready", (await LibraryVideo(client, goodId)).GetProperty("status").GetString());
        Assert.False(Directory.Exists(SourceFolder(corruptId)));
        await using var scope = factory.Services.CreateAsyncScope();
        var jobs = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs.AsNoTracking().ToListAsync();
        var failedJob = jobs.Single(job => job.VideoId == corruptId);
        Assert.Equal("Failed", failedJob.Status);
        Assert.False(string.IsNullOrWhiteSpace(failedJob.Error));
        Assert.Equal("Done", jobs.Single(job => job.VideoId == goodId).Status);
        using var file = await client.GetAsync($"https://{Host}/api/platform/catalog/videos/{corruptId}/file");
        Assert.Equal(HttpStatusCode.Conflict, file.StatusCode);
    }

    private static async Task<string?> JobStatus(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs.AsNoTracking()
            .Select(job => job.Status).SingleOrDefaultAsync();
    }
}
