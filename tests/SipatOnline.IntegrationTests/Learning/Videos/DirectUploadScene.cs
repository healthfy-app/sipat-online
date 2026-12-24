using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Learning.Videos;

/// <summary>
/// The operator against the API with a bucket in MinIO: the upload steps that the direct upload tests share.
/// </summary>
public abstract class DirectUploadScene : IDisposable
{
    protected const string Host = "ops.localhost";

    protected const long MaxSize = VideoUploadRules.MaximumSizeBytes;

    protected static readonly byte[] Mp4 = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0, 9, 9, 9, 9];

    protected readonly string root = Path.Combine(Path.GetTempPath(), $"sipat-direct-upload-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private protected async Task<WebApplicationFactory<Program>> StartFactory(
        string connectionString, MinioFixture? minio, bool directUpload, bool converts)
    {
        var factory = new SipatOnlineApiFactory(connectionString).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:PlatformCatalog:StoragePath", Path.Combine(root, "storage"));
            if (minio is not null)
            {
                foreach (var (key, value) in minio.ApiSettings)
                {
                    builder.UseSetting(key, value);
                }
            }

            builder.UseSetting($"{R2StorageOptions.SectionName}:DirectUpload", directUpload ? "true" : "false");
            if (converts)
            {
                builder.UseSetting("SipatOnline:VideoConversion:Enabled", "true");
                builder.UseSetting("SipatOnline:VideoConversion:WorkPath", Path.Combine(root, "work"));
                builder.UseSetting("SipatOnline:VideoConversion:RunInBackground", "false");
            }
        });
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        return factory;
    }

    protected static async Task<HttpClient> OperatorClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{Host}"),
            AllowAutoRedirect = false
        });
        using var login = await Send(client, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    protected static async Task<HttpResponseMessage> Send(HttpClient client, string path, object body)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        return await client.SendAsync(request);
    }

    protected static Task<HttpResponseMessage> Start(HttpClient client, string contentType, long sizeBytes) =>
        Send(client, "/api/platform/catalog/videos/uploads", new { contentType, sizeBytes });

    protected static Task<HttpResponseMessage> Complete(
        HttpClient client, Guid videoId, string title, long durationMilliseconds, Guid? courseId) =>
        Send(client, $"/api/platform/catalog/videos/uploads/{videoId:D}/complete", new { title, durationMilliseconds, courseId });

    protected static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"{response.StatusCode}: {text}");
        Assert.Equal(code, JsonDocument.Parse(text).RootElement.GetProperty("code").GetString());
    }

    protected static async Task<JsonElement> Read(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
}
