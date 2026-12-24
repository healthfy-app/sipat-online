using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// The API with video conversion on folders of its own, and the upload and conversion steps that its tests share.
/// </summary>
public abstract class VideoConversionScene : IDisposable
{
    protected const string Host = "ops.localhost";

    protected static readonly byte[] TinyMp4 = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    protected readonly string root = Path.Combine(Path.GetTempPath(), $"sipat-conversion-{Guid.NewGuid():N}");

    protected string WorkPath => Path.Combine(root, "work");

    protected string StoragePath => Path.Combine(root, "storage");

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    protected string SourceFolder(Guid videoId) => Path.Combine(WorkPath, videoId.ToString("N"));

    protected async Task<WebApplicationFactory<Program>> StartFactory(
        string connectionString, bool enabled = true, bool runInBackground = false)
    {
        var factory = new SipatOnlineApiFactory(connectionString).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:PlatformCatalog:StoragePath", StoragePath);
            if (enabled)
            {
                builder.UseSetting("SipatOnline:VideoConversion:Enabled", "true");
                builder.UseSetting("SipatOnline:VideoConversion:WorkPath", WorkPath);
                builder.UseSetting("SipatOnline:VideoConversion:RunInBackground", runInBackground ? "true" : "false");
            }
        });
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        return factory;
    }

    protected static async Task<bool> ConvertNext(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().ProcessNextAsync(CancellationToken.None);
    }

    protected static async Task<HttpClient> OperatorClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{Host}"),
            AllowAutoRedirect = false
        });
        using var login = await Send(client, HttpMethod.Post, "/api/platform/identity/login",
            new LoginRequest("platform-operator", "PlatformPassword123"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    protected static async Task<JsonElement> Upload(HttpClient client, byte[] bytes, string title)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"https://{Host}/api/identity/antiforgery");
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        content.Add(file, "video", "video.mp4");
        content.Add(new StringContent(title), "title");
        content.Add(new StringContent("1234"), "durationMilliseconds");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://{Host}/api/platform/catalog/videos") { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await Read(response);
    }

    protected static async Task<JsonElement> LibraryVideo(HttpClient client, Guid videoId)
    {
        var library = await client.GetFromJsonAsync<JsonElement>($"https://{Host}/api/platform/catalog/videos");
        return library.EnumerateArray()
            .Select(item => item.GetProperty("video"))
            .Single(video => video.GetProperty("id").GetGuid() == videoId);
    }

    protected static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, object body)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"https://{Host}/api/identity/antiforgery");
        using var request = new HttpRequestMessage(method, $"https://{Host}{path}") { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        return await client.SendAsync(request);
    }

    protected static async Task<JsonElement> Read(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    protected async Task<string> GenerateVideo(string name, int seconds, string size = "1280x720")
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
                     "-f", "lavfi", "-i", $"testsrc=duration={seconds}:size={size}:rate=25",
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
