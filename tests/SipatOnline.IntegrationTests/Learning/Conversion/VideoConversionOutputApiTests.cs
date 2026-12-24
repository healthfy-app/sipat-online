using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// The renditions made of a new upload and of older videos, which stay online while they are converted.
/// </summary>
public sealed class VideoConversionOutputApiTests : VideoConversionScene
{
    [DockerFfmpegFact]
    public async Task Uploads_as_processing_then_converts_a_full_hd_original_to_1080p_720p_and_480p()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var source = await GenerateVideo("source.mp4", seconds: 2, size: "1920x1080");

        var uploaded = await Upload(client, await File.ReadAllBytesAsync(source), "Uso de EPI");
        Assert.Equal("Processing", uploaded.GetProperty("status").GetString());
        Assert.False(uploaded.GetProperty("hasSd480").GetBoolean());
        Assert.False(uploaded.GetProperty("hasFhd1080").GetBoolean());
        var videoId = uploaded.GetProperty("id").GetGuid();
        Assert.Equal("Processing", (await LibraryVideo(client, videoId)).GetProperty("status").GetString());
        Assert.True(Directory.Exists(SourceFolder(videoId)));

        Assert.True(await ConvertNext(factory));

        var ready = await LibraryVideo(client, videoId);
        Assert.Equal("Ready", ready.GetProperty("status").GetString());
        Assert.True(ready.GetProperty("hasFhd1080").GetBoolean());
        Assert.True(ready.GetProperty("hasSd480").GetBoolean());
        Assert.Equal("video/mp4", ready.GetProperty("contentType").GetString());
        Assert.InRange(ready.GetProperty("durationMilliseconds").GetInt64(), 1850, 2150);
        var storage = factory.Services.GetRequiredService<IPlatformCourseVideoStorage>();
        await using (var fhd = await storage.OpenReadAsync(videoId, VideoRendition.Fhd1080, default))
        {
            Assert.NotNull(fhd);
        }

        await using (var sd = await storage.OpenReadAsync(videoId, VideoRendition.Sd480, default))
        {
            Assert.NotNull(sd);
        }

        await using (var hd = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, default))
        {
            Assert.NotNull(hd);
            Assert.Equal(hd!.Length, ready.GetProperty("sizeBytes").GetInt64());
        }

        Assert.False(Directory.Exists(SourceFolder(videoId)));
        Assert.False(await ConvertNext(factory));
        await using var scope = factory.Services.CreateAsyncScope();
        var job = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs.SingleAsync();
        Assert.Equal("Done", job.Status);
        Assert.Equal(1, job.Attempts);
        Assert.NotNull(job.FinishedAt);
    }

    [DockerFfmpegFact]
    public async Task Converts_older_videos_without_taking_them_offline()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var bytes = await File.ReadAllBytesAsync(await GenerateVideo("old.mp4", seconds: 2));
        var videoId = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var storage = scope.ServiceProvider.GetRequiredService<IPlatformCourseVideoStorage>();
            await using var stream = new MemoryStream(bytes);
            Assert.True((await storage.SaveAsync(videoId, stream, "video/mp4", bytes.Length, default)).IsSuccess);
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
            {
                Id = videoId,
                Title = "Vídeo antigo",
                ContentType = "video/mp4",
                SizeBytes = bytes.Length,
                DurationMilliseconds = 2000,
                // from when an upload became 720p and 1080p only: it gains the 480p too
                HasFhd1080 = true,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
            // one that failed lately is passed over by the nights, not by whoever asks for all of them
            var queue = scope.ServiceProvider.GetRequiredService<IConversionJobs>();
            db.VideoConversionJobs.Add(new VideoConversionJobEntity
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                Status = VideoConversionJobEntity.Failed,
                CreatedAt = DateTimeOffset.UtcNow,
                FinishedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
            Assert.Empty(await queue.WithoutSd480Async(DateTimeOffset.UtcNow.AddDays(-1), default));
            Assert.Equal([videoId], await queue.WithoutSd480Async(DateTimeOffset.UtcNow.AddDays(1), default));
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<ConversionQueue>()
                .EnqueueMissingSd480Async(CancellationToken.None));
            // Asking again does not queue the same video twice.
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<ConversionQueue>()
                .EnqueueMissingSd480Async(CancellationToken.None));
        }

        var queued = await LibraryVideo(client, videoId);
        Assert.Equal("Ready", queued.GetProperty("status").GetString());
        Assert.False(queued.GetProperty("hasSd480").GetBoolean());
        Assert.True(Directory.Exists(SourceFolder(videoId)));
        Assert.Equal(bytes, await Read720p(factory, videoId));

        Assert.True(await ConvertNext(factory));

        var converted = await LibraryVideo(client, videoId);
        Assert.Equal("Ready", converted.GetProperty("status").GetString());
        Assert.True(converted.GetProperty("hasSd480").GetBoolean());
        // People may be watching: the 720p is not re-encoded, byte for byte the same file, same metadata.
        Assert.Equal(bytes, await Read720p(factory, videoId));
        Assert.Equal(bytes.Length, converted.GetProperty("sizeBytes").GetInt64());
        Assert.Equal("video/mp4", converted.GetProperty("contentType").GetString());
        await using (var sd = await factory.Services.GetRequiredService<IPlatformCourseVideoStorage>()
                         .OpenReadAsync(videoId, VideoRendition.Sd480, default))
        {
            Assert.NotNull(sd);
        }

        Assert.False(Directory.Exists(SourceFolder(videoId)));
    }

    private static async Task<byte[]> Read720p(WebApplicationFactory<Program> factory, Guid videoId)
    {
        await using var stream = await factory.Services.GetRequiredService<IPlatformCourseVideoStorage>()
            .OpenReadAsync(videoId, VideoRendition.Hd720, default);
        Assert.NotNull(stream);
        using var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);
        return copy.ToArray();
    }
}
