using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// A participant with a video of the catalog, outside the development playback provider: the seeded videos, the API
/// and the sign-in that the playback tests share.
/// </summary>
public abstract class CatalogPlaybackScene
{
    protected static readonly byte[] VideoBytes = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    protected static readonly byte[] WebmBytes = [0x1A, 0x45, 0xDF, 0xA3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    // Different from VideoBytes so a test can tell which rendition was served.
    protected static readonly byte[] Sd480Bytes = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 9, 9, 9, 9, 8, 8, 8, 8];

    protected static readonly byte[] Fhd1080Bytes = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 7, 7, 7, 7, 6, 6, 6, 6];

    protected sealed record Seeded(Guid VideoId, Guid TrackId, Guid LessonId);

    protected static WebApplicationFactory<Program> CatalogFactory(string connectionString) =>
        new SipatOnlineApiFactory(connectionString, developmentSampleEnabled: true)
            .WithWebHostBuilder(builder => builder.UseSetting("SipatOnline:Learning:Playback:Provider", "Catalog"));

    protected static async Task<Seeded> Seed(WebApplicationFactory<Program> factory, string? secondParticipant = null, bool hasSd480 = false, bool webm = false, bool hasFhd1080 = false)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.LearningAssignments.ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, DateTimeOffset.UtcNow));
        if (secondParticipant is not null)
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PlatformIdentityUser>>();
            var user = new PlatformIdentityUser
            {
                Id = Guid.NewGuid(),
                UserName = $"account-{Guid.NewGuid():N}",
                TenantId = SipatOnlineApiFactory.DefaultTenantId,
                EmployeeIdentifier = secondParticipant,
                NormalizedEmployeeIdentifier = secondParticipant.ToUpperInvariant(),
                DisplayName = secondParticipant,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            Assert.True((await users.CreateAsync(user, "ParticipantPassword123")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, PlatformRoles.Participant)).Succeeded);
        }

        var videoId = Guid.NewGuid();
        var sourceBytes = webm ? WebmBytes : VideoBytes;
        var contentType = webm ? "video/webm" : "video/mp4";
        var storage = scope.ServiceProvider.GetRequiredService<IPlatformCourseVideoStorage>();
        await using var stream = new MemoryStream(sourceBytes);
        Assert.True((await storage.SaveAsync(videoId, stream, contentType, sourceBytes.Length, CancellationToken.None)).IsSuccess);
        if (hasSd480)
        {
            var path = Path.GetTempFileName();
            try
            {
                await File.WriteAllBytesAsync(path, Sd480Bytes);
                await storage.SaveRenditionAsync(videoId, VideoRendition.Sd480, path, CancellationToken.None);
            }
            finally { File.Delete(path); }
        }

        if (hasFhd1080)
        {
            var path = Path.GetTempFileName();
            try
            {
                await File.WriteAllBytesAsync(path, Fhd1080Bytes);
                await storage.SaveRenditionAsync(videoId, VideoRendition.Fhd1080, path, CancellationToken.None);
            }
            finally { File.Delete(path); }
        }

        db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
        {
            Id = videoId,
            Title = "Vídeo de produção",
            ContentType = contentType,
            SizeBytes = sourceBytes.Length,
            DurationMilliseconds = 1000,
            HasSd480 = hasSd480,
            HasFhd1080 = hasFhd1080,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        using var admin = Client(factory);
        await Call(admin, "/api/identity/login", HttpMethod.Post, new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);
        var trackId = await LaunchedTraining.OfOneDayAsync(factory.Services, admin, videoId);
        using var participant = Client(factory);
        await Login(participant, "participant-demo");
        var experience = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}");
        return new Seeded(videoId, trackId, experience.GetProperty("lessons")[0].GetProperty("id").GetGuid());
    }

    protected static async Task Cleanup(WebApplicationFactory<Program> factory, Seeded seed)
    {
        await factory.Services.GetRequiredService<IPlatformCourseVideoStorage>().DeleteAsync(seed.VideoId, CancellationToken.None);
    }

    protected static Task Login(HttpClient client, string identifier) =>
        Call(client, "/api/identity/login", HttpMethod.Post,
            new LoginRequest(identifier, "ParticipantPassword123"), HttpStatusCode.NoContent);

    protected static HttpClient Client(WebApplicationFactory<Program> factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    protected static async Task<JsonElement> Call(HttpClient client, string path, HttpMethod method, object body,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery");
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        if (expected == HttpStatusCode.NoContent) return default;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }
}
