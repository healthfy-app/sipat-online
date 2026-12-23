using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.Infrastructure.Persistence.Learning.Certificates;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// A company with two units, each with its coordinator, and one of everything in both. Every name, title and text that is
/// of the other unit, of who has no unit, or of a draft of the company has <see cref="Hidden"/> in it: the coordinator of
/// Vila Velha reads it nowhere.
/// </summary>
internal sealed class CoordinatorScenario : IAsyncDisposable
{
    public const string Hidden = "Zserra";
    public const string Password = "SenhaInicial123";
    public static readonly Guid Tenant = SipatOnlineApiFactory.DefaultTenantId;

    private CoordinatorScenario(TrainingAudienceScenario company) => Company = company;

    public TrainingAudienceScenario Company { get; }

    /// <summary>Cida, who coordinates Vila Velha.</summary>
    public HttpClient Cida { get; private set; } = null!;

    public Guid VilaVelha { get; private set; }

    public Guid Serra { get; private set; }

    public Guid SerraSector { get; private set; }

    public Guid CidaId { get; private set; }

    public Guid Vera { get; private set; }

    /// <summary>A collaborator of Serra.</summary>
    public Guid Sergio { get; private set; }

    /// <summary>Who coordinates Serra.</summary>
    public Guid Selma { get; private set; }

    public Guid Unplaced { get; private set; }

    /// <summary>Only of Vila Velha.</summary>
    public Guid Own { get; private set; }

    /// <summary>Only of Serra, live.</summary>
    public Guid Theirs { get; private set; }

    /// <summary>The whole company's, still a draft.</summary>
    public Guid Draft { get; private set; }

    /// <summary>The whole company's, live.</summary>
    public Guid Everyones { get; private set; }

    /// <summary>Of both units, live.</summary>
    public Guid Both { get; private set; }

    /// <summary>A game of the company, made by its administrator.</summary>
    public Guid Game { get; private set; }

    public Guid Link { get; private set; }

    public Guid Request { get; private set; }

    public Guid RequestWithoutUnit { get; private set; }

    /// <summary>Someone waiting to come in, who said they are of Vila Velha.</summary>
    public Guid Paulo { get; private set; }

    public Guid RosterLine { get; private set; }

    public Guid Certificate { get; private set; }

    public long Comment { get; private set; }

    public long VerasComment { get; private set; }

    public long Help { get; private set; }

    public long VerasHelp { get; private set; }

    public long GeneralMessage { get; private set; }

    public long VerasMessage { get; private set; }

    public Guid ChatReport { get; private set; }

    public SipatOnlineApiFactory Factory => Company.Factory;

    public static async Task<CoordinatorScenario> StartAsync()
    {
        var scenario = new CoordinatorScenario(await TrainingAudienceScenario.StartAsync());
        await scenario.PeopleAsync();
        await scenario.TrainingsAsync();
        await scenario.EntryAsync();
        await scenario.WordsAsync();
        scenario.Cida = await scenario.SignInAsync("cida");
        return scenario;
    }

    public async Task<HttpClient> SignInAsync(string login)
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://integration-test.localhost"), AllowAutoRedirect = false });
        await SendAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, Password), HttpStatusCode.NoContent);
        return client;
    }

    public async Task<JsonElement> GetAsync(string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await Cida.GetAsync(path);
        return await ReadAsync(response, $"GET {path}", expected);
    }

    public Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, HttpStatusCode expected = HttpStatusCode.OK) =>
        SendAsync(Cida, method, path, body, expected);

    /// <param name="company">The company the operation is inside of, at its own address.</param>
    public static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string path, object? body, HttpStatusCode expected = HttpStatusCode.OK, Guid? company = null)
    {
        using var response = await RespondAsync(client, method, path, body, company);
        return await ReadAsync(response, $"{method} {path}", expected);
    }

    public static async Task<HttpResponseMessage> RespondAsync(HttpClient client, HttpMethod method, string path, object? body, Guid? company = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body ?? new { }) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (company is { } id) request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, id.ToString());
        return await client.SendAsync(request);
    }

    public async Task<T> QueryAsync<T>(Func<PlatformDbContext, Task<T>> read)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<PlatformDbContext>());
    }

    /// <summary>The content of a training, as the editor names it.</summary>
    public Task<Guid> CourseAsync(Guid training) => QueryAsync(db => db.SipatEvents.Where(item => item.Id == training).Select(item => item.CourseId).SingleAsync());

    /// <summary>
    /// Everything that is not of Vila Velha, as it is kept: the same before and after whatever its coordinator tries.
    /// </summary>
    public Task<string> OthersAsync() => QueryAsync(async db =>
    {
        Guid[] trainings = [Theirs, Draft, Everyones, Both];
        var courses = await db.SipatEvents.AsNoTracking().Where(item => trainings.Contains(item.Id)).OrderBy(item => item.Id).Select(item => item.CourseId).ToListAsync();
        return JsonSerializer.Serialize(new
        {
            people = await db.Users.AsNoTracking().Where(item => item.TenantId == Tenant && item.UnitId != VilaVelha).OrderBy(item => item.Id)
                .Select(item => new { item.Id, item.DisplayName, item.EmployeeIdentifier, item.RegistrationNumber, item.Email, item.Phone, item.UnitId, item.SectorId, item.IsActive, item.PasswordHash, item.SecurityStamp }).ToListAsync(),
            everyone = await db.Users.CountAsync(item => item.TenantId == Tenant),
            roles = await db.UserRoles.AsNoTracking().OrderBy(item => item.UserId).ThenBy(item => item.RoleId).ToListAsync(),
            coordinators = await db.UnitCoordinators.AsNoTracking().OrderBy(item => item.UserId).ThenBy(item => item.UnitId).ToListAsync(),
            units = await db.CompanyUnits.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.IsActive }).ToListAsync(),
            sectors = await db.CompanyUnitSectors.AsNoTracking().Where(item => item.UnitId != VilaVelha).OrderBy(item => item.UnitId).ThenBy(item => item.SectorId).Select(item => new { item.UnitId, item.SectorId }).ToListAsync(),
            trainings = await db.SipatEvents.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Title, item.Status, item.StartsAt, item.EndsAt, item.CourseId }).ToListAsync(),
            targets = await db.SipatEventTargets.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.SipatEventId, item.UnitId, item.SectorId }).ToListAsync(),
            videos = await db.PlatformCourseVideoLinks.AsNoTracking().Where(item => courses.Contains(item.CourseId)).OrderBy(item => item.CourseId).ThenBy(item => item.Position)
                .Select(item => new { item.CourseId, item.VideoId, item.TitleOverride }).ToListAsync(),
            contents = await db.PlatformCourses.AsNoTracking().Where(item => courses.Contains(item.Id)).OrderBy(item => item.Id).Select(item => new { item.Id, item.Title, item.Status }).ToListAsync(),
            games = await db.PlatformCourseModuleLinks.AsNoTracking().OrderBy(item => item.CourseId).ThenBy(item => item.Order).Select(item => new { item.CourseId, item.ModuleId }).ToListAsync(),
            modules = await db.GameModules.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Title }).ToListAsync(),
            days = await db.LearningTracks.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.SipatEventId, item.CurrentRevisionId }).ToListAsync(),
            requests = await db.SignupRequests.AsNoTracking().Where(item => item.UnitId != VilaVelha).OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.Status, item.UnitId, item.RegistrationNumber }).ToListAsync(),
            links = await db.SignupLinks.AsNoTracking().Where(item => item.UnitId != VilaVelha).OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.UnitId, item.IsOpen, item.KeyHash, item.Misses, item.Instant, item.Gate }).ToListAsync(),
            roster = await db.SignupRoster.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.UnitId }).ToListAsync(),
            help = await db.HelpRequests.AsNoTracking().Where(item => item.RequesterId != Vera).OrderBy(item => item.Id).Select(item => new { item.Id, item.Status, item.LastAnswerId }).ToListAsync(),
            comments = await db.VideoComments.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.RemovedAt, item.HiddenAt, item.ParentId }).ToListAsync(),
            reports = await db.VideoCommentReports.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.ResolvedAt }).ToListAsync(),
            muted = await db.ChatMutes.AsNoTracking().OrderBy(item => item.UserId).Select(item => item.UserId).ToListAsync(),
            pictures = await db.UserPictures.AsNoTracking().OrderBy(item => item.UserId).Select(item => item.UserId).ToListAsync(),
            certificates = await db.ParticipationCertificates.CountAsync()
        });
    });

    /// <summary>What identifies the other unit, its people and what is theirs: none of it comes in an answer.</summary>
    public IReadOnlyList<string> HiddenIds() =>
    [
        .. new[] { Serra, SerraSector, Sergio, Selma, Unplaced, Theirs, Draft, Link, Request, RequestWithoutUnit, RosterLine, Certificate, ChatReport }.Select(id => id.ToString("D"))
    ];

    public async ValueTask DisposeAsync()
    {
        Cida?.Dispose();
        await Company.DisposeAsync();
    }

    private async Task PeopleAsync()
    {
        VilaVelha = await Company.UnitAsync("Vila Velha");
        Serra = await Company.UnitAsync($"{Hidden} unidade");
        await Company.Send(HttpMethod.Post, $"/api/admin/registry/units/{VilaVelha}/sectors", new { names = new[] { "Produção" } });
        var registry = await Company.Send(HttpMethod.Post, $"/api/admin/registry/units/{Serra}/sectors", new { names = new[] { $"{Hidden} setor" } });
        SerraSector = registry.GetProperty("sectors").EnumerateArray().Single(item => item.GetProperty("name").GetString() == $"{Hidden} setor").GetProperty("id").GetGuid();
        CidaId = await Company.PersonAsync("cida", VilaVelha);
        Vera = await Company.PersonAsync("vera", VilaVelha);
        Sergio = await Company.PersonAsync($"{Hidden}.sergio", Serra, SerraSector);
        Selma = await Company.PersonAsync($"{Hidden}.selma", Serra);
        Unplaced = await Company.PersonAsync($"{Hidden}.solto");
        await Company.Send(HttpMethod.Put, $"/api/admin/users/{CidaId}/coordination", new { unitIds = new[] { VilaVelha } });
        await Company.Send(HttpMethod.Put, $"/api/admin/users/{Selma}/coordination", new { unitIds = new[] { Serra } });
    }

    private async Task TrainingsAsync()
    {
        Own = await Company.TrainingAsync("SIPAT de Vila Velha", 1, (VilaVelha, null));
        Theirs = await Company.TrainingAsync($"{Hidden} SIPAT", 1, (Serra, null));
        Draft = await Company.TrainingAsync($"{Hidden} rascunho", 1);
        Everyones = await Company.TrainingAsync("SIPAT de todos", 1);
        Both = await Company.TrainingAsync("SIPAT das duas", 1, (VilaVelha, null), (Serra, null));
        foreach (var training in new[] { Own, Theirs, Everyones, Both }) await Company.LaunchAsync(training);
        Game = (await Company.Send(HttpMethod.Post, "/api/admin/training-editor/modules", Quiz("Jogo da empresa"), HttpStatusCode.Created)).GetProperty("id").GetGuid();

        Certificate = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await QueryAsync(async db =>
        {
            // the video of the other unit's training is the company's: its page says where each video is used
            var course = await db.SipatEvents.Where(item => item.Id == Theirs).Select(item => item.CourseId).SingleAsync();
            var video = await db.PlatformCourseVideoLinks.Where(item => item.CourseId == course).Select(item => item.VideoId).FirstAsync();
            await db.PlatformCourseVideos.Where(item => item.Id == video).ExecuteUpdateAsync(set => set.SetProperty(item => item.OwnerTenantId, Tenant).SetProperty(item => item.Title, "Vídeo da empresa"));
            var snapshot = new SipatOnline.Learning.Application.Certificates.ParticipationCertificate(Certificate, Tenant, Sergio, Theirs, $"{Hidden} Sérgio", "Empresa", $"{Hidden} SIPAT",
                now, now.AddDays(1), 60000, now, false, string.Empty);
            db.ParticipationCertificates.Add(new ParticipationCertificateEntity
            {
                Id = Certificate,
                TenantId = Tenant,
                ParticipantId = Sergio,
                SipatEventId = Theirs,
                EventTitle = $"{Hidden} SIPAT",
                IssuedAt = now,
                SnapshotJson = JsonSerializer.Serialize(snapshot)
            });
            db.UserPictures.Add(new UserPictureEntity { UserId = Sergio, TenantId = Tenant, Data = [0xFF, 0xD8, 0xFF, 0xD9], Version = "1", UpdatedAt = now });
            return await db.SaveChangesAsync();
        });
    }

    private async Task EntryAsync()
    {
        Link = (await Company.Send(HttpMethod.Post, "/api/admin/signup/links", SignupLink($"{Hidden} link", Serra))).GetProperty("id").GetGuid();
        await Company.Send(HttpMethod.Post, "/api/admin/signup/roster", new
        {
            dryRun = false,
            rows = new object[] { new { row = 2, name = $"{Hidden} Listado", registration = "9100", unit = $"{Hidden} unidade" }, new { row = 3, name = $"{Hidden} Outro Nome", registration = "9003" } }
        });
        (Request, RequestWithoutUnit, Paulo) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await QueryAsync(async db =>
        {
            RosterLine = await db.SignupRoster.Where(item => item.RegistrationNumber == "9100").Select(item => item.Id).SingleAsync();
            db.SignupRequests.AddRange(Waiting(Request, $"{Hidden} Pedido", "9001", Serra), Waiting(RequestWithoutUnit, $"{Hidden} Sem Unidade", "9002", null),
                // on the HR list under another name, which is of nobody the coordinator may know
                Waiting(Paulo, "Paulo Vila", "9003", VilaVelha));
            return await db.SaveChangesAsync();
        });
    }

    private async Task WordsAsync()
    {
        await QueryAsync(db => db.Tenants.Where(item => item.Id == Tenant).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.ChatEnabled, true).SetProperty(item => item.Plan, (int)CompanyPlan.Diamante)));
        var now = DateTimeOffset.UtcNow;
        ChatReport = Guid.NewGuid();
        await QueryAsync(async db =>
        {
            var theirs = CommentOf(Everyones, Sergio, $"{Hidden} comentário");
            var veras = CommentOf(Everyones, Vera, "Comentário de Vila Velha?");
            var removed = CommentOf(Both, Sergio, $"{Hidden} removido");
            (removed.RemovedAt, removed.RemovedBy) = (now, Selma);
            db.VideoComments.AddRange(theirs, veras, removed, CommentOf(Theirs, Selma, $"{Hidden} dentro"));
            var general = Message(null, Sergio, "No geral, de Serra");
            var ofVera = Message(null, Vera, "No geral, de Vila Velha");
            db.ChatMessages.AddRange(general, ofVera, Message(Serra, Sergio, $"{Hidden} no grupo"), Message(VilaVelha, Vera, "No grupo de Vila Velha"));
            var help = HelpOf(Sergio, $"{Hidden} não abre");
            var verasHelp = HelpOf(Vera, "O vídeo não abre");
            db.HelpRequests.AddRange(help, verasHelp, HelpOf(Selma, $"{Hidden} coordenação"), HelpOf(Unplaced, $"{Hidden} solto"));
            await db.SaveChangesAsync();
            (Comment, VerasComment, GeneralMessage, VerasMessage, Help, VerasHelp) = (theirs.Id, veras.Id, general.Id, ofVera.Id, help.Id, verasHelp.Id);
            // what is under Vera's: an answer of the other unit, and the company's, given by who coordinates it
            var answer = CommentOf(Everyones, Sergio, $"{Hidden} resposta");
            var official = CommentOf(Everyones, Selma, "Resposta da administração");
            (answer.ParentId, official.ParentId, official.FromCompany) = (veras.Id, veras.Id, true);
            db.VideoComments.AddRange(answer, official);
            db.VideoCommentReports.Add(new VideoCommentReportEntity { Id = Guid.NewGuid(), TenantId = Tenant, CommentId = theirs.Id, ReporterId = Vera, Category = "ofensa", CreatedAt = now });
            db.ChatReports.Add(new ChatReportEntity { Id = ChatReport, TenantId = Tenant, MessageId = general.Id, ReporterId = Vera, CreatedAt = now });
            foreach (var request in new[] { help, verasHelp })
                db.HelpMessages.Add(new HelpMessageEntity { RequestId = request.Id, AuthorId = request.RequesterId, Body = request.Excerpt, SentAt = now });
            return await db.SaveChangesAsync();
        });

        VideoCommentEntity CommentOf(Guid training, Guid author, string body) =>
            new() { TenantId = Tenant, SipatEventId = training, VideoReference = "video", VideoTitle = "Vídeo", AuthorId = author, Body = body, IsQuestion = body.Contains('?'), SentAt = now };

        ChatMessageEntity Message(Guid? unit, Guid author, string body) => new() { TenantId = Tenant, UnitId = unit, AuthorId = author, Body = body, SentAt = now };

        HelpRequestEntity HelpOf(Guid person, string text) =>
            new() { TenantId = Tenant, RequesterId = person, Subject = "video", Excerpt = text, OpenedAt = now, LastMessageAt = now, WaitingSince = now };
    }

    public static Dictionary<string, object?> SignupLink(string name, Guid? unit, bool instant = false, bool rosterOnly = false) => new()
    {
        ["name"] = name,
        ["unitId"] = unit,
        ["sectorId"] = null,
        ["rosterOnly"] = rosterOnly,
        ["instant"] = instant,
        ["maxPeople"] = 50,
        ["expiresAt"] = DateTimeOffset.UtcNow.AddDays(30),
        ["isOpen"] = true,
        ["registration"] = "required",
        ["email"] = "none",
        ["phone"] = "none",
        ["picture"] = "optional"
    };

    public static object Quiz(string title) => new
    {
        title,
        gameType = "Quiz",
        questions = new[] { new { text = "Usar o capacete é obrigatório?", options = new[] { "Sim", "Não" }, correctIndex = 0 } }
    };

    private static SignupRequestEntity Waiting(Guid id, string name, string registration, Guid? unit) => new()
    {
        Id = id,
        TenantId = Tenant,
        LinkName = "Link",
        Status = SignupStatus.Pending,
        Name = name,
        NameKey = name.ToUpperInvariant(),
        RegistrationNumber = registration,
        UnitId = unit,
        Login = registration,
        NormalizedLogin = registration,
        PasswordHash = "hash",
        Picture = [0xFF, 0xD8, 0xFF, 0xD9],
        PictureVersion = "1",
        ReceiptHash = $"recibo-{registration}",
        CreatedAt = DateTimeOffset.UtcNow
    };

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, string what, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{what}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0 || response.Content.Headers.ContentType?.MediaType?.Contains("json") != true) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
