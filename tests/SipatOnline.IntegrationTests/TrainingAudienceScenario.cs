using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Tenancy.Application.Provisioning;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>A company with units, sectors, people and trainings, driven through the API as its administrator does.</summary>
internal sealed class TrainingAudienceScenario : IAsyncDisposable
{
    private readonly PostgreSqlContainer postgres;
    private readonly bool ownsHost;
    private readonly Dictionary<string, Guid> people = [];

    private TrainingAudienceScenario(PostgreSqlContainer postgres, SipatOnlineApiFactory factory, HttpClient admin, Guid tenantId, bool ownsHost)
    {
        this.postgres = postgres;
        this.ownsHost = ownsHost;
        Factory = factory;
        Admin = admin;
        TenantId = tenantId;
    }

    public SipatOnlineApiFactory Factory { get; }

    public HttpClient Admin { get; }

    public Guid TenantId { get; }

    /// <param name="clock">The server's clock, for a test that counts per minute; none is the real one.</param>
    public static async Task<TrainingAudienceScenario> StartAsync(TimeProvider? clock = null)
    {
        var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        var factory = new SipatOnlineApiFactory(postgres.GetConnectionString(), clock: clock);
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        var admin = Client(factory);
        var scenario = new TrainingAudienceScenario(postgres, factory, admin, SipatOnlineApiFactory.DefaultTenantId, ownsHost: true);
        await scenario.Send(HttpMethod.Post, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);
        return scenario;
    }

    /// <summary>A second company on the same server and database, created by the operation, with its administrator signed in.</summary>
    public async Task<TrainingAudienceScenario> OtherCompanyAsync(string key, string name)
    {
        using var operation = await OperationAsync();
        var company = await SendAs(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest(key, name, "client-admin", $"{name} Admin", "CompanyAdminPassword123", "Diamante"), HttpStatusCode.Created);
        var scenario = new TrainingAudienceScenario(postgres, Factory, Client(Factory, $"{key}.localhost"), company.GetProperty("id").GetGuid(), ownsHost: false);
        await scenario.Send(HttpMethod.Post, "/api/identity/login", new LoginRequest("client-admin", "CompanyAdminPassword123"), HttpStatusCode.NoContent);
        return scenario;
    }

    public async Task<Guid> UnitAsync(string name) => Named(await Send(HttpMethod.Post, "/api/admin/registry/units", new { names = new[] { name } }), "units", name);

    public async Task<Guid> SectorAsync(string name) => Named(await Send(HttpMethod.Post, "/api/admin/registry/sectors", new { names = new[] { name } }), "sectors", name);

    /// <summary>A participant, created and then placed in the unit and sector given (as the administrator does).</summary>
    public async Task<Guid> PersonAsync(string login, Guid? unitId = null, Guid? sectorId = null)
    {
        var created = await Send(HttpMethod.Post, "/api/admin/users",
            new { loginIdentifier = login, displayName = login, initialPassword = "SenhaInicial123", role = "Participant" }, HttpStatusCode.Created);
        var id = created.GetProperty("id").GetGuid();
        people[login] = id;
        if (unitId is not null || sectorId is not null)
            await Send(HttpMethod.Put, $"/api/admin/users/{id:D}/profile", new { unitId, sectorId });
        return id;
    }

    /// <summary>The person, signed in to the company's portal.</summary>
    public async Task<HttpClient> SignInAsync(string login)
    {
        var client = Client(Factory);
        await SendAs(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, "SenhaInicial123"), HttpStatusCode.NoContent);
        return client;
    }

    /// <summary>The administrator whose session this is.</summary>
    public async Task<Guid> RootAsync() => (await Get("/api/identity/session")).GetProperty("id").GetGuid();

    /// <summary>Moves people to a unit (or out of any, with null) the way the list of collaborators does.</summary>
    public Task<JsonElement> PlaceAsync(string field, Guid? valueId, params string[] logins) =>
        Send(HttpMethod.Put, "/api/admin/users/placement", new { userIds = logins.Select(login => people[login]).ToArray(), field, valueId });

    /// <summary>A draft training that is live today, with one video in each of its days, for the groups given (none: the whole company).</summary>
    public async Task<Guid> TrainingAsync(string title, int days = 2, params (Guid? Unit, Guid? Sector)[] targets)
    {
        var id = (await CreateAsync(title, new { targets = Targets(targets) })).GetProperty("id").GetGuid();
        await PlanAsync(id, days);
        return id;
    }

    /// <summary>Creates a training saying (or not) who it is for, exactly as given.</summary>
    public Task<JsonElement> CreateAsync(string title, object audience, HttpStatusCode expected = HttpStatusCode.Created)
    {
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var body = JsonSerializer.SerializeToNode(new { title, description = (string?)null, startsAt = start, endsAt = start.AddDays(5) })!.AsObject();
        foreach (var (name, value) in JsonSerializer.SerializeToNode(audience)!.AsObject()) body[name] = value?.DeepClone();
        return Send(HttpMethod.Post, "/api/admin/sipats", body, expected);
    }

    public async Task PlanAsync(Guid sipatId, int days, string dayTitle = "Dia")
    {
        var start = DateTime.UtcNow.Date;
        var plan = new List<object>();
        for (var index = 0; index < days; index++)
        {
            var video = await VideoAsync($"{sipatId:N} dia {index + 1}");
            plan.Add(new { title = $"{dayTitle} {index + 1}", date = start.AddDays(index).ToString("yyyy-MM-dd"), subject = (string?)null, videoIds = new[] { video }, gameIds = Array.Empty<Guid>() });
        }

        await Send(HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days = plan });
    }

    /// <summary>Marks who the training is for: each group is a unit, a sector of a unit, or (no unit) a sector in every unit.</summary>
    public Task<JsonElement> AudienceAsync(Guid sipatId, (Guid? Unit, Guid? Sector)[] targets, HttpStatusCode expected = HttpStatusCode.OK) =>
        Send(HttpMethod.Put, $"/api/admin/sipats/{sipatId}/audience", Body(targets), expected);

    public Task<JsonElement> CountAsync(params (Guid? Unit, Guid? Sector)[] targets) =>
        Send(HttpMethod.Post, "/api/admin/registry/audience-count", Body(targets));

    public static (Guid? Unit, Guid? Sector)[] Targets(JsonElement audience) =>
        audience.GetProperty("targets").EnumerateArray().Select(item => (Optional(item, "unitId"), Optional(item, "sectorId"))).ToArray();

    private static object Body((Guid? Unit, Guid? Sector)[] targets) => new { targets = Targets(targets) };

    public static object[] Targets((Guid? Unit, Guid? Sector)[] targets) =>
        targets.Select(object (target) => new { unitId = target.Unit, sectorId = target.Sector }).ToArray();

    private static Guid? Optional(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetGuid() : null;

    public Task LaunchAsync(Guid sipatId) => Send(HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });

    /// <summary>How many days of the training the person has.</summary>
    public async Task<int> DaysAsync(string login, Guid sipatId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var person = people[login];
        return await db.LearningAssignments.CountAsync(assignment => assignment.ParticipantId == person && assignment.RevokedAt == null &&
            db.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == sipatId));
    }

    /// <summary>The person watched a little of the first day of the training.</summary>
    public async Task StartWatchingAsync(string login, Guid sipatId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var track = await db.LearningTracks.Where(item => item.SipatEventId == sipatId).OrderBy(item => item.DayPosition).FirstAsync();
        var lesson = await db.LearningLessons.FirstAsync(item => item.TrackId == track.Id && item.RevisionId == track.CurrentRevisionId);
        var now = DateTimeOffset.UtcNow;
        db.LearningProgress.Add(new LearningProgressEntity
        {
            Id = Guid.NewGuid(),
            TenantId = track.TenantId,
            ParticipantId = people[login],
            TrackId = track.Id,
            RevisionId = lesson.RevisionId,
            LessonId = lesson.Id,
            DurationMilliseconds = lesson.DurationMilliseconds,
            CompletionThresholdPercent = 90,
            LastPlaybackPositionMilliseconds = 1000,
            FirstStartedAt = now,
            LastAccessedAt = now
        });
        await db.SaveChangesAsync();
    }

    /// <summary>The first day of the training and its first lesson.</summary>
    public async Task<(Guid Track, Guid Lesson)> FirstLessonAsync(Guid sipatId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var track = await db.LearningTracks.Where(item => item.SipatEventId == sipatId).OrderBy(item => item.DayPosition).FirstAsync();
        var lesson = await db.LearningLessons.FirstAsync(item => item.TrackId == track.Id && item.RevisionId == track.CurrentRevisionId);
        return (track.Id, lesson.Id);
    }

    /// <summary>The first day of the training was handed to one person, as older versions let the administrator do.</summary>
    public async Task HandFirstDayAsync(string login, Guid sipatId)
    {
        var (trackId, _) = await FirstLessonAsync(sipatId);
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        db.LearningAssignments.Add(new LearningAssignmentEntity
        {
            Id = Guid.NewGuid(),
            TenantId = TenantId,
            TrackId = trackId,
            ParticipantId = people[login],
            AssignedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    public async Task<JsonElement> Get(string path)
    {
        using var response = await Admin.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    public Task<JsonElement> Send(HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        SendAs(Admin, method, path, body, expected);

    /// <summary>A write with the antiforgery token, as the page sends it, by any signed-in client.</summary>
    public static async Task<JsonElement> SendAs(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{method} {path}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    /// <summary>The operation, signed in to its own portal.</summary>
    public async Task<HttpClient> OperationAsync()
    {
        var operation = Factory.CreateClient(new() { BaseAddress = new Uri("https://ops.localhost"), AllowAutoRedirect = false });
        var token = (await operation.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/platform/identity/login")
        {
            Content = JsonContent.Create(new LoginRequest("platform-operator", "PlatformPassword123"))
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await operation.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return operation;
    }

    /// <summary>A second company shares the server and the database: only the company that started them stops them.</summary>
    public async ValueTask DisposeAsync()
    {
        Admin.Dispose();
        if (!ownsHost) return;
        await Factory.DisposeAsync();
        await postgres.DisposeAsync();
    }

    public static Guid[] Ids(JsonElement element, string property) =>
        element.GetProperty(property).EnumerateArray().Select(item => item.GetGuid()).ToArray();

    private static Guid Named(JsonElement registry, string list, string name) =>
        registry.GetProperty(list).EnumerateArray().Single(item => item.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();

    private async Task<Guid> VideoAsync(string title)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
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

    private static HttpClient Client(SipatOnlineApiFactory factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });
}
