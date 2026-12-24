using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Tenancy.Application.Provisioning;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// What the operator's company settings answer (people limit, 3D character, turning a company off and on, creating it
/// with a plan and a limit, the audit each change leaves) and what the company's appearance refuses. Written before
/// these routes moved into their module, so that the move keeps every status and every message.
/// </summary>
public sealed class CompanySettingsApiTests
{
    private const string LimitMessage = "O limite de acessos deve ser um número a partir de 1, ou ficar em branco para não ter limite.";
    private const string MissingCompany = "A empresa não foi encontrada.";

    [DockerFact]
    public async Task People_limit_takes_a_number_or_nothing_and_refuses_the_rest()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "limite-acessos");
        var path = $"/api/platform/companies/{company:D}/people-limit";

        Assert.Equal(50, (await SendAsync(operation, HttpMethod.Put, path, new { maxPeople = 50 })).GetProperty("maxPeople").GetInt32());
        Assert.Equal(JsonValueKind.Null, (await SendAsync(operation, HttpMethod.Put, path, new { maxPeople = (int?)null })).GetProperty("maxPeople").ValueKind);
        foreach (var refused in new[] { 0, 1_000_001 })
            await RefusedAsync(operation, HttpMethod.Put, path, new { maxPeople = refused }, HttpStatusCode.BadRequest, LimitMessage, "tenant.people_limit.invalid");
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{Guid.NewGuid():D}/people-limit", new { maxPeople = 5 },
            HttpStatusCode.NotFound, MissingCompany, "tenant.people_limit.not_found");
    }

    [DockerFact]
    public async Task Avatar_3d_switch_shows_in_the_company_branding()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "personagem-3d");
        var path = $"/api/platform/companies/{company:D}/avatar-3d";
        using var visitor = Client(factory, "personagem-3d.localhost");

        Assert.False((await SendAsync(operation, HttpMethod.Put, path, new { enabled = false })).GetProperty("avatar3d").GetBoolean());
        Assert.False((await GetAsync(visitor, "/api/tenant/branding")).GetProperty("avatar3d").GetBoolean());
        Assert.True((await SendAsync(operation, HttpMethod.Put, path, new { enabled = true })).GetProperty("avatar3d").GetBoolean());
        Assert.True((await GetAsync(visitor, "/api/tenant/branding")).GetProperty("avatar3d").GetBoolean());
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{Guid.NewGuid():D}/avatar-3d", new { enabled = false },
            HttpStatusCode.NotFound, MissingCompany, "tenant.avatar_3d.not_found");
    }

    [DockerFact]
    public async Task Login_page_signup_is_turned_off_and_on_by_the_operation()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "cadastro-login");
        var path = $"/api/platform/companies/{company:D}/login-signup";
        using var visitor = Client(factory, "cadastro-login.localhost");

        // the first answer is kept in memory: the switch has to reach past it
        Assert.True((await GetAsync(visitor, "/api/signup/available")).GetProperty("door").GetBoolean());
        Assert.False((await SendAsync(operation, HttpMethod.Put, path, new { enabled = false })).GetProperty("loginSignup").GetBoolean());
        Assert.False((await GetAsync(visitor, "/api/signup/available")).GetProperty("door").GetBoolean());
        Assert.False(Assert.Single((await GetAsync(operation, "/api/platform/dashboard")).EnumerateArray(), item => item.GetProperty("id").GetGuid() == company)
            .GetProperty("loginSignup").GetBoolean());
        Assert.True((await SendAsync(operation, HttpMethod.Put, path, new { enabled = true })).GetProperty("loginSignup").GetBoolean());
        Assert.True((await GetAsync(visitor, "/api/signup/available")).GetProperty("door").GetBoolean());
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{Guid.NewGuid():D}/login-signup", new { enabled = false },
            HttpStatusCode.NotFound, "A empresa solicitada não foi encontrada.", "identity.platform_directory.tenant_not_found");
    }

    [DockerFact]
    public async Task A_deactivated_company_stops_answering_at_once_and_comes_back()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "liga-desliga");
        var path = $"/api/platform/companies/{company:D}/status";
        using var visitor = Client(factory, "liga-desliga.localhost");

        // the first visit leaves the address in the cache: turning the company off has to reach past it
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(visitor, "/api/tenant/branding"));
        Assert.False((await SendAsync(operation, HttpMethod.Put, path, new { isActive = false })).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(visitor, "/api/tenant/branding"));
        Assert.True((await SendAsync(operation, HttpMethod.Put, path, new { isActive = true })).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(visitor, "/api/tenant/branding"));
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{Guid.NewGuid():D}/status", new { isActive = false },
            HttpStatusCode.NotFound, MissingCompany, "tenant.status.not_found");
    }

    [DockerFact]
    public async Task A_company_created_with_plan_and_limit_keeps_both()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);

        var created = await SendAsync(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("plano-limite", "Plano e Limite", "plano-admin", "Admin", "AdminPassword123", "Ouro", 30), HttpStatusCode.Created);
        var id = created.GetProperty("id").GetGuid();
        var listed = Assert.Single((await GetAsync(operation, "/api/platform/dashboard")).EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal("Ouro", listed.GetProperty("plan").GetString());
        // the pages inside the company ask for it alone: the same the list says of it, and nothing of a company that is not there
        Assert.Equal(listed.GetRawText(), (await GetAsync(operation, $"/api/platform/companies/{id:D}")).GetRawText());
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(operation, $"/api/platform/companies/{Guid.NewGuid():D}"));
        Assert.Equal(30, await QueryAsync(factory, db => db.Tenants.Where(item => item.Id == id).Select(item => item.MaxPeople).SingleAsync()));

        await RefusedAsync(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("limite-zero", "Limite Zero", "zero-admin", "Admin", "AdminPassword123", "Ouro", 0),
            HttpStatusCode.BadRequest, LimitMessage, "tenant.people_limit.invalid");
        await RefusedAsync(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("plano-ruim", "Plano Ruim", "ruim-admin", "Admin", "AdminPassword123", "Platina"),
            HttpStatusCode.BadRequest, "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.", "tenant.plan.invalid");
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{id:D}/plan", new { plan = "Platina" },
            HttpStatusCode.BadRequest, "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.", "tenant.plan.invalid");
        await RefusedAsync(operation, HttpMethod.Put, $"/api/platform/companies/{Guid.NewGuid():D}/plan", new { plan = "Ouro" },
            HttpStatusCode.NotFound, "A empresa não foi encontrada.", "tenant.plan.not_found");
        Assert.Equal(0, await QueryAsync(factory, db => db.Tenants.CountAsync(item => item.Key == "limite-zero" || item.Key == "plano-ruim")));
    }

    [DockerFact]
    public async Task Operator_changes_leave_an_audit_trail()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "trilha-auditoria");
        var path = $"/api/platform/companies/{company:D}";

        await SendAsync(operation, HttpMethod.Put, $"{path}/plan", new { plan = "Prata" });
        await SendAsync(operation, HttpMethod.Put, $"{path}/people-limit", new { maxPeople = 10 });
        await SendAsync(operation, HttpMethod.Put, $"{path}/avatar-3d", new { enabled = false });
        await SendAsync(operation, HttpMethod.Put, $"{path}/status", new { isActive = false });

        var subject = company.ToString("D");
        var actions = await QueryAsync(factory, db => db.AuditEntries.Where(item => item.SubjectId == subject).Select(item => item.Action).ToListAsync());
        // the plan twice: the company is created with its first plan, and then it changes
        Assert.Equal(2, actions.Count(action => action == "tenant.plan.changed"));
        Assert.Equal(1, actions.Count(action => action == "tenant.people_limit.changed"));
        Assert.Equal(1, actions.Count(action => action == "tenant.avatar_3d.disabled"));
        Assert.Equal(1, actions.Count(action => action == "tenant.deactivated"));
    }

    [DockerFact]
    public async Task Plan_catalog_changes_leave_an_audit_trail()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        var company = await CreateAsync(operation, "catalogo-auditoria");
        var course = Guid.NewGuid();
        await QueryAsync(factory, async db =>
        {
            db.PlatformCourses.Add(new PlatformCourseEntity
            {
                Id = course,
                Title = "Assunto da auditoria",
                CreatedAt = DateTimeOffset.UtcNow,
                Status = (int)PlatformCourseStatus.Published
            });
            return await db.SaveChangesAsync();
        });

        await SendAsync(operation, HttpMethod.Put, "/api/platform/catalog/plan-subjects/Bronze", new { excludedCourseIds = new[] { course } }, HttpStatusCode.NoContent);
        await SendAsync(operation, HttpMethod.Put, $"/api/platform/catalog/plan-subjects/courses/{course:D}/company", new { companyId = company }, HttpStatusCode.NoContent);

        var actions = await QueryAsync(factory, db => db.AuditEntries
            .Where(item => item.SubjectId == "Bronze" || item.SubjectId == course.ToString("D")).Select(item => item.Action).ToListAsync());
        Assert.Equal(1, actions.Count(action => action == "plan.subjects.changed"));
        Assert.Equal(1, actions.Count(action => action == "plan.subject.company.changed"));
    }

    [DockerFact]
    public async Task Appearance_refusals_keep_their_status_and_message()
    {
        await using var postgres = await StartAsync();
        await using var factory = await FactoryAsync(postgres);
        using var operation = await OperatorAsync(factory);
        await CreateAsync(operation, "aparencia-recusas", "Diamante");
        using var admin = Client(factory, "aparencia-recusas.localhost");
        await SendAsync(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("aparencia-admin", "AdminPassword123"), HttpStatusCode.NoContent);

        var png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC";
        var text = Convert.ToBase64String("isto não é uma imagem, é só texto comprido"u8.ToArray());
        var refusals = new (object Body, HttpStatusCode Status, string Detail, string Code)[]
        {
            (Appearance(logo: png, removeLogo: true), HttpStatusCode.BadRequest, "Escolha entre enviar uma logo ou remover a atual.", "tenant.appearance.logo_conflict"),
            (Appearance(logo: new string('A', 349_529)), HttpStatusCode.RequestEntityTooLarge, "Envie uma logo PNG de até 256 KB.", "tenant.appearance.logo_too_large"),
            (Appearance(logo: "não é base64!"), HttpStatusCode.BadRequest, "O arquivo da logo não é válido.", "tenant.appearance.logo_unreadable"),
            (Appearance(logo: new string('A', 349_528)), HttpStatusCode.RequestEntityTooLarge, "Envie uma logo PNG de até 256 KB.", "tenant.appearance.logo_too_large"),
            (Appearance(logo: text), HttpStatusCode.BadRequest, "Envie um PNG válido de até 256 KB e 2000 × 2000 pixels.", "tenant.appearance.logo_invalid"),
            (Appearance(banner: png, removeBanner: true), HttpStatusCode.BadRequest, "Escolha entre enviar um banner ou remover o atual.", "tenant.appearance.banner_conflict"),
            (Appearance(banner: "não é base64!"), HttpStatusCode.BadRequest, "O arquivo do banner não é válido.", "tenant.appearance.banner_unreadable"),
            (Appearance(banner: Convert.ToBase64String(new byte[1_500_001])), HttpStatusCode.RequestEntityTooLarge, "Envie um banner de até 1,5 MB.", "tenant.appearance.banner_too_large"),
            (Appearance(banner: text), HttpStatusCode.BadRequest, "Envie um banner em PNG, JPEG ou WebP de até 1,5 MB.", "tenant.appearance.banner_invalid"),
            (Appearance(primaryColor: "azul"), HttpStatusCode.BadRequest, "A cor deve estar no formato hexadecimal #RRGGBB.", "tenant.brand_color.invalid")
        };
        foreach (var (body, status, detail, code) in refusals)
            await RefusedAsync(admin, HttpMethod.Put, "/api/tenant/branding/appearance", body, status, detail, code);
    }

    private static object Appearance(string primaryColor = "#123456", string? logo = null, bool removeLogo = false, string? banner = null, bool removeBanner = false) =>
        new { primaryColor, secondaryColor = "#FFFFFF", logoBase64 = logo, removeLogo, bannerBase64 = banner, removeBanner };

    private static async Task<PostgreSqlContainer> StartAsync()
    {
        var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        return postgres;
    }

    private static async Task<SipatOnlineApiFactory> FactoryAsync(PostgreSqlContainer postgres)
    {
        var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        return factory;
    }

    private static async Task<HttpClient> OperatorAsync(SipatOnlineApiFactory factory)
    {
        var operation = Client(factory, "ops.localhost");
        await SendAsync(operation, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        return operation;
    }

    private static async Task<Guid> CreateAsync(HttpClient operation, string key, string plan = "Bronze")
    {
        var admin = key.Split('-')[0] + "-admin";
        var created = await SendAsync(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest(key, "Empresa " + key, admin, "Admin", "AdminPassword123", plan), HttpStatusCode.Created);
        return created.GetProperty("id").GetGuid();
    }

    private static HttpClient Client(SipatOnlineApiFactory factory, string host) =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    private static async Task<T> QueryAsync<T>(SipatOnlineApiFactory factory, Func<PlatformDbContext, Task<T>> query)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<PlatformDbContext>());
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> RawAsync(HttpClient client, HttpMethod method, string path, object body)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await RawAsync(client, method, path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{method} {path}: expected {expected}, received {response.StatusCode}: {text}");
        if (string.IsNullOrWhiteSpace(text)) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    /// <summary>The refusal keeps its status and its message; where the code is the title today, the title too.</summary>
    private static async Task RefusedAsync(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode status, string detail, string? title = null)
    {
        var problem = await SendAsync(client, method, path, body, status);
        Assert.Equal(detail, problem.GetProperty("detail").GetString());
        if (title is null) return;
        Assert.Equal(title, problem.GetProperty("title").GetString());
        // the code of the refusal comes with it, as with every other error of the platform
        Assert.Equal(title, problem.TryGetProperty("code", out var code) ? code.GetString() : null);
    }
}
