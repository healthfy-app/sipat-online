using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Sipats;

public sealed class SipatPlanApiTests
{
    [DockerFact]
    public async Task Administrator_BuildsADraftWeek_LaunchesItBesideAnotherPublished_AndReusesAnotherSipat()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, developmentSampleEnabled: true);
        Guid firstVideo, secondVideo, thirdVideo;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            firstVideo = await AddVideoAsync(db, "A1V1 - Abertura");
            secondVideo = await AddVideoAsync(db, "A1V2 - Encerramento");
            thirdVideo = await AddVideoAsync(db, "A1V3 - Pausa ativa");
        }

        using var admin = Client(factory);
        await Send(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);

        // the administrator sees what a day can be made of, read only
        var catalog = await Get(admin, "/api/admin/sipat-catalog");
        Assert.Equal(3, catalog.GetProperty("videos").GetArrayLength()); // standalone videos of the library are offered too

        // a SIPAT starts as a draft, with the days of a week
        var start = new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero);
        var created = await Send(admin, HttpMethod.Post, "/api/admin/sipats",
            new SipatEventDataRequestBody("SIPAT 2026", null, start, start.AddDays(2)), HttpStatusCode.Created);
        var sipatId = created.GetProperty("id").GetGuid();
        Assert.Equal("Draft", created.GetProperty("status").GetString());

        var days = new[]
        {
            Day("Boa postura e movimento", "2026-11-09", firstVideo),
            Day("Mente tranquila", "2026-11-10", secondVideo, thirdVideo)
        };
        var saved = await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days });
        Assert.Equal(2, saved.GetArrayLength());
        Assert.Equal("Mente tranquila", saved[1].GetProperty("title").GetString());

        var summaries = await Get(admin, "/api/admin/sipat-plans");
        var summary = Assert.Single(summaries.EnumerateArray(), item => item.GetProperty("sipatEventId").GetGuid() == sipatId);
        Assert.Equal(2, summary.GetProperty("days").GetInt32());
        Assert.Equal(3, summary.GetProperty("videos").GetInt32());

        // the draft may keep a day without videos (the video editor fills it), but it cannot go live like that
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan",
            new { days = new[] { Day("Sem vídeos", "2026-11-09") } });
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { }, HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days });
        // a training holds each video once: the same video on two days is refused
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan",
            new { days = new[] { Day("Um", "2026-11-09", firstVideo), Day("Dois", "2026-11-10", firstVideo) } }, HttpStatusCode.BadRequest);
        // a video that does not exist is refused
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan",
            new { days = new[] { Day("Vídeo fantasma", "2026-11-09", Guid.NewGuid()) } }, HttpStatusCode.BadRequest);

        // the sample company already has a published SIPAT: another training goes live beside it
        var sipats = await Get(admin, "/api/admin/sipats");
        var other = Assert.Single(sipats.GetProperty("items").EnumerateArray(), item => item.GetProperty("status").GetString() == "Published");
        var otherId = other.GetProperty("id").GetGuid();
        int otherTracksBefore;
        await using (var scope = factory.Services.CreateAsyncScope())
            otherTracksBefore = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningTracks.CountAsync(track => track.SipatEventId == otherId);

        var launched = await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });
        Assert.Equal(2, launched.GetProperty("created").GetInt32());
        sipats = await Get(admin, "/api/admin/sipats");
        Assert.Equal(2, sipats.GetProperty("items").EnumerateArray().Count(item => item.GetProperty("status").GetString() == "Published"));
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.Equal(otherTracksBefore, await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningTracks.CountAsync(track => track.SipatEventId == otherId));
        var launchedAgain = await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });
        Assert.Equal(0, launchedAgain.GetProperty("created").GetInt32());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var tracks = await db.LearningTracks.AsNoTracking().Where(track => track.SipatEventId == sipatId).OrderBy(track => track.DayPosition).ToListAsync();
            Assert.Equal([1, 2], tracks.Select(track => track.DayPosition!.Value));
            Assert.Equal("Boa postura e movimento", tracks[0].DayTitle);
            Assert.Equal(new DateOnly(2026, 11, 9), tracks[0].DayDate);
            Assert.Equal(1, await db.LearningLessons.CountAsync(lesson => lesson.TrackId == tracks[0].Id));
            Assert.Equal(2, await db.LearningLessons.CountAsync(lesson => lesson.TrackId == tracks[1].Id));
            // it was published once, by the first of the two, and the history says so
            var subject = sipatId.ToString("D");
            Assert.Equal(1, await db.AuditEntries.CountAsync(entry => entry.Action == "sipat.published" && entry.SubjectId == subject));
            Assert.Equal(2, await db.AuditEntries.CountAsync(entry => entry.Action == "learning.sipat.launched" && entry.SubjectId == subject));
        }

        // next year's SIPAT starts from this one: same themes, new days, dates left to the new start date
        var next = await Send(admin, HttpMethod.Post, "/api/admin/sipats",
            new SipatEventDataRequestBody("SIPAT 2027", null, start.AddYears(1), start.AddYears(1).AddDays(2)), HttpStatusCode.Created);
        var nextId = next.GetProperty("id").GetGuid();
        var copy = await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{nextId}/plan/copy-from/{sipatId}", new { });
        Assert.Equal(2, copy.GetArrayLength());
        Assert.Equal("Boa postura e movimento", copy[0].GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, copy[0].GetProperty("date").ValueKind);
        Assert.NotEqual(saved[0].GetProperty("id").GetGuid(), copy[0].GetProperty("id").GetGuid());

        // the card of a training: what it has, how long it runs, and its content (for the cover)
        var card = Assert.Single((await Get(admin, "/api/admin/sipat-plans")).EnumerateArray(), item => item.GetProperty("sipatEventId").GetGuid() == sipatId);
        Assert.NotEqual(Guid.Empty, card.GetProperty("courseId").GetGuid());
        Assert.True(card.GetProperty("durationMilliseconds").GetInt64() > 0);
        Assert.Equal(JsonValueKind.Null, card.GetProperty("coverVersion").ValueKind);

        // a training never delivered can be deleted; one that went to the participants stays in the history
        await Send(admin, HttpMethod.Delete, $"/api/admin/sipats/{nextId}", new { }, HttpStatusCode.NoContent);
        Assert.DoesNotContain((await Get(admin, "/api/admin/sipats")).GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == nextId);
        var delivered = await Send(admin, HttpMethod.Delete, $"/api/admin/sipats/{sipatId}", new { }, HttpStatusCode.Conflict);
        Assert.Equal("sipat.delivered", delivered.GetProperty("code").GetString());

        // an empty SIPAT cannot go live
        var empty = await Send(admin, HttpMethod.Post, "/api/admin/sipats",
            new SipatEventDataRequestBody("SIPAT vazia", null, start.AddYears(2), start.AddYears(2).AddDays(1)), HttpStatusCode.Created);
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{empty.GetProperty("id").GetGuid()}/plan/launch", new { }, HttpStatusCode.BadRequest);
    }

    [DockerFact]
    public async Task ParticipantWhoArrivesAfterThePublication_GetsTheLiveDays()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, developmentSampleEnabled: true);
        Guid video;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            video = await AddVideoAsync(scope.ServiceProvider.GetRequiredService<PlatformDbContext>(), "A1V1 - Abertura");
        }

        using var admin = Client(factory);
        await Send(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);
        // a SIPAT that is live now (the sample company's own one is cancelled to leave room for it)
        var existing = await Get(admin, "/api/admin/sipats");
        foreach (var item in existing.GetProperty("items").EnumerateArray().Where(item => item.GetProperty("status").GetString() == "Published"))
            await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{item.GetProperty("id").GetGuid()}/cancel", new { });
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero); // the day of the plan decides when the SIPAT ends: today keeps it live
        var created = await Send(admin, HttpMethod.Post, "/api/admin/sipats",
            new SipatEventDataRequestBody("SIPAT em andamento", null, start, start.AddDays(5)), HttpStatusCode.Created);
        var sipatId = created.GetProperty("id").GetGuid();
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days = new[] { Day("Boa postura", start.ToString("yyyy-MM-dd"), video) } });
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });

        // someone created after the publication starts with the day already there
        await Send(admin, HttpMethod.Post, "/api/admin/users",
            new { loginIdentifier = "chegou.depois", displayName = "Chegou Depois", initialPassword = "SenhaInicial123", role = "Participant" }, HttpStatusCode.Created);
        using var participant = Client(factory);
        await Send(participant, HttpMethod.Post, "/api/identity/login", new LoginRequest("chegou.depois", "SenhaInicial123"), HttpStatusCode.NoContent);
        var tracks = await Get(participant, "/api/learning/tracks");
        Assert.Equal(["Boa postura"], tracks.EnumerateArray().Select(item => item.GetProperty("dayTitle").GetString()));

        // and a person already in the company before is also caught up when the days are updated
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });
        Assert.Single((await Get(participant, "/api/learning/tracks")).EnumerateArray());
    }

    private static object Day(string title, string date, params Guid[] videos) =>
        new { title, date, subject = (string?)null, videoIds = videos, gameIds = Array.Empty<Guid>() };

    private static async Task<Guid> AddVideoAsync(PlatformDbContext db, string title)
    {
        var id = Guid.NewGuid();
        db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
        {
            Id = id,
            Title = title,
            ContentType = "video/mp4",
            SizeBytes = 16,
            DurationMilliseconds = 5000,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return id;
    }

    private static HttpClient Client(SipatOnlineApiFactory factory) =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });

    private static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    private static async Task<JsonElement> Send(HttpClient client, HttpMethod method, string path, object body,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        if (expected == HttpStatusCode.NoContent) return default;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    private sealed record SipatEventDataRequestBody(string Title, string? Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
}
