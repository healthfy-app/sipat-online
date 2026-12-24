using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Infrastructure.Conversion;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// The worker stops and leaves the job alone once its lease is taken, converts in a folder per job and stays off when
/// told to.
/// </summary>
public sealed class VideoWorkerLeaseTests : VideoJobScene
{
    private const string Host = "ops.localhost";

    private string JobsPath => Path.Combine(WorkPath, "jobs");

    [DockerFfmpegFact]
    public async Task A_processor_that_lost_its_lease_leaves_the_job_alone()
    {
        // The default renewal (30 s) never ticks during a 2 s conversion: the fenced Done write is what refuses.
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        await AssertTakenOverJobIsLeftAlone(factory, seconds: 2);
    }

    [DockerFfmpegFact]
    public async Task A_processor_stops_converting_as_soon_as_its_lease_is_taken()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(
            postgres.ConnectionString, leaseDuration: "00:00:05", leaseRenewInterval: "00:00:00.200");
        var watch = Stopwatch.StartNew();
        await AssertTakenOverJobIsLeftAlone(factory, seconds: 90, watch);
        // A 90 s source takes far longer than this to become 720p and 480p: ffmpeg was cancelled.
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"took {watch.Elapsed}");
    }

    [DockerFfmpegFact]
    public async Task Converts_in_a_folder_per_job_and_removes_it()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var videoId = await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo("job.mp4", seconds: 2)));

        Assert.True(await ConvertNext(factory));

        Assert.True(Directory.Exists(JobsPath), "the conversion did not work in WorkPath/jobs");
        Assert.Empty(Directory.EnumerateFileSystemEntries(JobsPath));
        Assert.False(Directory.Exists(Path.Combine(WorkPath, videoId.ToString("N"))));
        Assert.Equal(VideoConversionJobEntity.Done, (await Jobs(factory)).Single().Status);
    }

    [Fact]
    public void Does_not_start_the_worker_when_RunInBackground_is_false()
    {
        using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:VideoConversion:Enabled", "true");
            builder.UseSetting("SipatOnline:VideoConversion:WorkPath", WorkPath);
            builder.UseSetting("SipatOnline:VideoConversion:RunInBackground", "false");
        });

        Assert.DoesNotContain(factory.Services.GetServices<IHostedService>(), service => service is VideoConversionWorker);
    }

    [DockerFfmpegFact]
    public async Task A_processor_that_lost_its_lease_uploads_no_more_renditions()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(
            postgres.ConnectionString, leaseDuration: "00:01:00", leaseRenewInterval: "00:00:00.200");
        using var client = await OperatorClient(factory);
        var videoId = await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo("lost-upload.mp4", seconds: 2)));
        var uploads = new List<VideoRendition>();
        using var decorated = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            var original = services.Single(service => service.ServiceType == typeof(IPlatformCourseVideoStorage));
            services.Remove(original);
            services.AddSingleton<IPlatformCourseVideoStorage>(provider => new TakeOverAfterFirstUpload(
                (IPlatformCourseVideoStorage)original.ImplementationFactory!(provider),
                uploads,
                async conversion =>
                {
                    await TakeOver(factory);
                    // it noticed: what it gave the storage to stop by was cancelled
                    await Eventually.CancelledAsync(conversion);
                }));
        }));

        await using (var scope = decorated.Services.CreateAsyncScope())
        {
            Assert.True(await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().ProcessNextAsync(CancellationToken.None));
        }

        Assert.Equal(new[] { VideoRendition.Hd720 }, uploads);
        var row = (await Jobs(factory)).Single();
        Assert.Equal(VideoConversionJobEntity.Running, row.Status);
        Assert.Equal("other", row.LeasedBy);
        Assert.Equal(videoId, row.VideoId);
    }

    private sealed class TakeOverAfterFirstUpload(
        IPlatformCourseVideoStorage inner, List<VideoRendition> uploads, Func<CancellationToken, Task> afterFirstUpload) : IPlatformCourseVideoStorage
    {
        public Task<Result<StoredPlatformVideo>> SaveAsync(
            Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) =>
            inner.SaveAsync(videoId, content, contentType, declaredSize, cancellationToken);

        public async Task SaveRenditionAsync(
            Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken)
        {
            // The upload ignores the token on purpose: only the processor's own check can stop a later upload.
            await inner.SaveRenditionAsync(videoId, rendition, filePath, CancellationToken.None);
            uploads.Add(rendition);
            if (uploads.Count == 1)
            {
                await afterFirstUpload(cancellationToken);
            }
        }

        public Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) =>
            inner.OpenReadAsync(videoId, rendition, cancellationToken);

        public Task<VideoByteRange?> OpenRangeAsync(
            Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken) =>
            inner.OpenRangeAsync(videoId, rendition, from, to, cancellationToken);

        public Uri? PlaybackOrigin => inner.PlaybackOrigin;

        public Task<Uri?> GetPlaybackUrlAsync(
            Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken) =>
            inner.GetPlaybackUrlAsync(videoId, rendition, validFor, cancellationToken);

        public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken) => inner.DeleteAsync(videoId, cancellationToken);
    }

    private async Task AssertTakenOverJobIsLeftAlone(WebApplicationFactory<Program> factory, int seconds, Stopwatch? watch = null)
    {
        using var client = await OperatorClient(factory);
        var videoId = await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo($"taken-{seconds}.mp4", seconds)));
        await using var scope = factory.Services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>();
        var claimed = await scope.ServiceProvider.GetRequiredService<ConversionQueue>().ClaimNextAsync(CancellationToken.None);
        Assert.NotNull(claimed);
        Assert.Equal(videoId, claimed!.VideoId);
        await TakeOver(factory);
        watch?.Restart();

        await processor.ProcessClaimedAsync(claimed, CancellationToken.None);
        watch?.Stop();

        var job = (await Jobs(factory)).Single();
        Assert.Equal(VideoConversionJobEntity.Running, job.Status);
        Assert.Equal("other", job.LeasedBy);
        Assert.Null(job.Error);
        await using (var check = factory.Services.CreateAsyncScope())
        {
            var video = await check.ServiceProvider.GetRequiredService<PlatformDbContext>().PlatformCourseVideos.AsNoTracking()
                .SingleAsync(item => item.Id == videoId);
            Assert.Equal("Processing", video.Status);
            Assert.Null(video.ProcessingError);
        }

        // The new owner still needs the original.
        Assert.True(File.Exists(ConversionWorkspace.SourcePath(factory.Services.GetRequiredService<VideoConversionOptions>(), videoId)));
        Assert.True(Directory.Exists(JobsPath), "the conversion did not work in WorkPath/jobs");
        Assert.Empty(Directory.EnumerateFileSystemEntries(JobsPath));
    }

    private static async Task<HttpClient> OperatorClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{Host}"),
            AllowAutoRedirect = false
        });
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"https://{Host}/api/identity/antiforgery");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://{Host}/api/platform/identity/login")
        {
            Content = JsonContent.Create(new LoginRequest("platform-operator", "PlatformPassword123"))
        };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var login = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    private static async Task<Guid> Upload(HttpClient client, byte[] bytes)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"https://{Host}/api/identity/antiforgery");
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        content.Add(file, "video", "video.mp4");
        content.Add(new StringContent("Vídeo"), "title");
        content.Add(new StringContent("1234"), "durationMilliseconds");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://{Host}/api/platform/catalog/videos") { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    private async Task<string> GenerateVideo(string name, int seconds)
    {
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, name);
        var info = new ProcessStartInfo("ffmpeg")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in new[]
                 {
                     "-hide_banner", "-nostdin", "-y",
                     "-f", "lavfi", "-i", $"testsrc=duration={seconds}:size=1280x720:rate=25",
                     "-f", "lavfi", "-i", $"sine=duration={seconds}",
                     "-c:v", "libx264", "-preset", "ultrafast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", path
                 })
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await output;
        Assert.True(process.ExitCode == 0, await error);
        return path;
    }
}
