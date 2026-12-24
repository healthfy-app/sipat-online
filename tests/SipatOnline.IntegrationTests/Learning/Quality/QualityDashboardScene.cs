using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// Companies with playback sessions seeded in the database, and the operator who reads them.
/// </summary>
public abstract class QualityDashboardScene
{
    protected static readonly Guid CompanyId = SipatOnlineApiFactory.DefaultTenantId;

    protected sealed record Seeded(
        Guid SipatA, Guid SipatB, Guid SipatC, Guid SipatOfOtherCompany, Guid P2, Guid P3,
        Guid CompanyWithoutSessions, Guid CompanyOutsidePeriod);

    protected static async Task<Seeded> Seed(SipatOnlineApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

        var otherCompany = AddCompany(db, "other-company");
        var emptyCompany = AddCompany(db, "empty-company");
        var outsideCompany = AddCompany(db, "outside-company");
        var sipatA = AddSipat(db, CompanyId, "SIPAT A", new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));
        var sipatB = AddSipat(db, CompanyId, "SIPAT B", new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero));
        var sipatC = AddSipat(db, CompanyId, "SIPAT C", new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
        var otherSipat = AddSipat(db, otherCompany, "SIPAT de outra empresa", new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero));
        AddSipat(db, emptyCompany, "SIPAT vazia", new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero));
        AddSipat(db, outsideCompany, "SIPAT antiga", new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero));

        var p1 = AddParticipant(db, "p1");
        var p2 = AddParticipant(db, "p2");
        var p3 = AddParticipant(db, "p3");
        var video = Guid.NewGuid();
        db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
        {
            Id = video,
            Title = "Vídeo de teste",
            ContentType = "video/mp4",
            SizeBytes = 1,
            DurationMilliseconds = 1000,
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.PlaybackQualitySessions.AddRange(
            Row(CompanyId, sipatA, p1, video, 1, "2026-11-12T13:30:00Z", 1000, false, 0, 0, 60_000, "Phone", "4g", "720p", null, "storage"),
            Row(CompanyId, sipatA, p1, video, 1, "2026-11-12T13:40:00Z", 3000, false, 2, 3_000, 57_000, "Desktop", null, "720p", null, "storage"),
            Row(CompanyId, sipatA, p3, video, 2, "2026-11-12T20:10:00Z", 2000, false, 1, 15_000, 85_000, "Phone", "3g", "480p", null, "server", "stall"),
            Row(CompanyId, sipatA, p2, null, null, "2026-11-12T20:20:00Z", null, true, 0, 0, 0, "Phone", "3g", "single", "Network"),
            Row(otherCompany, otherSipat, p1, video, 1, "2026-11-12T13:30:00Z", 9000, false, 5, 9_000, 1_000, "Phone", "4g", "720p", null),
            Row(CompanyId, sipatC, p1, video, 1, "2026-10-02T13:30:00Z", 9000, false, 5, 9_000, 1_000, "Phone", "4g", "720p", null));
        await db.SaveChangesAsync();
        return new Seeded(sipatA, sipatB, sipatC, otherSipat, p2, p3, emptyCompany, outsideCompany);
    }

    protected static PlaybackQualitySessionEntity Row(
        Guid tenant, Guid sipat, Guid participant, Guid? video, int? day, string startedAt, long? startup, bool neverStarted,
        int stallCount, long stallMs, long watchedMs, string device, string? connection, string quality, string? errorKind,
        string? delivery = null, string? fallbackReason = null) => new()
        {
            Delivery = delivery,
            FallbackReason = fallbackReason,
            Id = Guid.NewGuid(),
            TenantId = tenant,
            ParticipantId = participant,
            TrackId = Guid.NewGuid(),
            SipatEventId = sipat,
            DayPosition = day,
            LessonId = Guid.NewGuid(),
            VideoId = video,
            PlaybackSessionId = Guid.NewGuid(),
            StartedAt = DateTimeOffset.Parse(startedAt, System.Globalization.CultureInfo.InvariantCulture),
            TimezoneOffsetMinutes = -180,
            StartupMilliseconds = startup,
            NeverStarted = neverStarted,
            StallCount = stallCount,
            StallMilliseconds = stallMs,
            WatchedMilliseconds = watchedMs,
            ErrorKind = errorKind,
            Quality = quality,
            ConnectionType = connection,
            Device = device,
            ReceivedAt = DateTimeOffset.UtcNow
        };

    protected static Guid AddCompany(PlatformDbContext db, string key)
    {
        var id = Guid.NewGuid();
        db.Tenants.Add(new TenantEntity
        {
            Id = id,
            Key = key,
            Name = key,
            PrimaryColor = "#111111",
            SecondaryColor = "#222222",
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        });
        return id;
    }

    protected static Guid AddSipat(PlatformDbContext db, Guid tenant, string title, DateTimeOffset startsAt)
    {
        var id = Guid.NewGuid();
        var content = new PlatformCourseEntity { Id = Guid.NewGuid(), Title = title, CreatedAt = DateTimeOffset.UtcNow, TenantId = tenant };
        db.PlatformCourses.Add(content);
        db.SipatEvents.Add(new SipatEventEntity
        {
            Id = id,
            CourseId = content.Id,
            TenantId = tenant,
            Title = title,
            StartsAt = startsAt,
            EndsAt = startsAt.AddDays(5),
            CreatedAt = DateTimeOffset.UtcNow,
            Status = SipatEventStatus.Published
        });
        return id;
    }

    protected static Guid AddParticipant(PlatformDbContext db, string name)
    {
        var id = Guid.NewGuid();
        db.Users.Add(new PlatformIdentityUser
        {
            Id = id,
            UserName = $"account-{id:N}",
            NormalizedUserName = $"ACCOUNT-{id:N}".ToUpperInvariant(),
            TenantId = CompanyId,
            EmployeeIdentifier = $"participant-{name}",
            NormalizedEmployeeIdentifier = $"PARTICIPANT-{name}".ToUpperInvariant(),
            DisplayName = $"Participante {name}",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        });
        return id;
    }

    protected static async Task<HttpClient> OperatorClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = Client(factory, "ops.localhost");
        await Login(client, "platform-operator", "PlatformPassword123", "/api/platform/identity/login");
        return client;
    }

    protected static Task<HttpClient> OperatorClient(WebApplicationFactory<Program> factory) => OperatorClientAsync(factory);

    protected static async Task<JsonElement> Get(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    protected static async Task Login(HttpClient client, string identifier, string password, string path = "/api/identity/login")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        { Content = JsonContent.Create(new LoginRequest(identifier, password)) };
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery");
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    protected static HttpClient Client(WebApplicationFactory<Program> factory, string host) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });
}
