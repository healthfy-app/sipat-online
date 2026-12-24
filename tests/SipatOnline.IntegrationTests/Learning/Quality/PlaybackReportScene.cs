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
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// A participant with a video, and the reports of playback quality that its tests send.
/// </summary>
public abstract class PlaybackReportScene
{
    protected static readonly byte[] VideoBytes = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    protected static readonly Guid DefaultTenant = SipatOnlineApiFactory.DefaultTenantId;

    protected sealed record Seeded(Guid VideoId, Guid TrackId, Guid LessonId);

    protected static Dictionary<string, object?> Body(Seeded seed, Guid id, int stallCount) => new()
    {
        ["id"] = id,
        ["lessonId"] = seed.LessonId,
        ["playbackSessionId"] = Guid.NewGuid(),
        ["startedAt"] = DateTimeOffset.UtcNow.AddMinutes(-2),
        ["timezoneOffsetMinutes"] = -180,
        ["startupMs"] = 800,
        ["neverStarted"] = false,
        ["stallCount"] = stallCount,
        ["stallMs"] = 1200,
        ["watchedMs"] = 60_000,
        ["errorKind"] = null,
        ["quality"] = "720p",
        ["qualitySwitches"] = 1,
        ["connectionType"] = "4g",
        ["downlinkMbps"] = 8.5,
        ["device"] = "phone"
    };

    protected static Task<JsonElement> Post(HttpClient client, Seeded seed, Dictionary<string, object?> body, HttpStatusCode expected) =>
        Call(client, $"/api/learning/tracks/{seed.TrackId}/playback-quality", HttpMethod.Post, body, expected);

    protected static async Task<List<PlaybackQualitySessionEntity>> Rows(WebApplicationFactory<Program> factory, Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        return await db.PlaybackQualitySessions.AsNoTracking().Where(item => item.Id == id).ToListAsync();
    }

    protected static WebApplicationFactory<Program> Factory(string connectionString) =>
        new SipatOnlineApiFactory(connectionString, developmentSampleEnabled: true)
            .WithWebHostBuilder(builder => builder.UseSetting("SipatOnline:Learning:Playback:Provider", "Catalog"));

    protected static async Task<Seeded> Seed(WebApplicationFactory<Program> factory, string? secondParticipant = null)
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
        var storage = scope.ServiceProvider.GetRequiredService<IPlatformCourseVideoStorage>();
        await using var stream = new MemoryStream(VideoBytes);
        Assert.True((await storage.SaveAsync(videoId, stream, "video/mp4", VideoBytes.Length, CancellationToken.None)).IsSuccess);
        db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
        {
            Id = videoId,
            Title = "Vídeo de produção",
            ContentType = "video/mp4",
            SizeBytes = VideoBytes.Length,
            DurationMilliseconds = 1000,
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
