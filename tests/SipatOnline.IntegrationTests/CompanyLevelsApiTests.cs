using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api;
using SipatOnline.Api.Endpoints;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Provisioning;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>Who may touch whose account in a company: nobody acts on an account of their own level or above.</summary>
public sealed class CompanyLevelsApiTests
{
    [DockerFact]
    public async Task An_administrator_does_not_take_the_access_of_another_and_corrects_their_record()
    {
        await using var company = await LevelsScenario.StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/status", new { isActive = false }));
        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/password", new { newPassword = "OutraSenha123" }));
        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/login", new { loginIdentifier = "outro-login" }));
        // the record of another one is theirs to correct
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/display-name", new { displayName = "Bruno Lima Neto" }));
        // not their own access, which would lock them out; their own name is
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/status", new { isActive = false }));
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/display-name", new { displayName = "Ana Souza" }));
        // a collaborator's is theirs to change
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.PersonId}/status", new { isActive = false }));

        var other = await company.AccountAsync(company.OtherAdminId);
        Assert.True(other.IsActive);
        Assert.Equal("Bruno Lima Neto", other.DisplayName);
        Assert.True((await company.AccountAsync(company.AdminId)).IsActive);
        Assert.False((await company.AccountAsync(company.PersonId)).IsActive);
    }

    [DockerFact]
    public async Task The_operation_never_leaves_a_company_without_an_active_administrator()
    {
        await using var company = await LevelsScenario.StartAsync();

        // both at the same time: one of them stays
        var answers = await Task.WhenAll(
            company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/status", new { isActive = false }),
            company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/status", new { isActive = false }));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Order());

        var left = (await company.AccountAsync(company.AdminId)).IsActive ? company.AdminId : company.OtherAdminId;
        var gone = left == company.AdminId ? company.OtherAdminId : company.AdminId;
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{left}/status", new { isActive = false }));
        Assert.True((await company.AccountAsync(left)).IsActive);

        // nor by any other of the ways an administrator leaves
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Post, "/api/admin/users/delete", new { userIds = new[] { left } }));
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Delete, $"/api/admin/users/{left}/administrator", new { }));
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/platform/companies/{company.CompanyId}/employees/status", new { userIds = new[] { left }, isActive = false }, inside: false));
        Assert.True((await company.AccountAsync(left)).IsActive);

        // the one taken out can come back, and then the other may go
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{gone}/status", new { isActive = true }));
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{left}/status", new { isActive = false }));
    }
}

/// <summary>A company with two administrators and a collaborator, and the operation looking at it.</summary>
internal sealed class LevelsScenario : IAsyncDisposable
{
    private const string Password = "SenhaInicial123";
    private readonly PostgreSqlContainer postgres;

    private LevelsScenario(PostgreSqlContainer postgres, SipatOnlineApiFactory factory, HttpClient operation, HttpClient admin, Guid companyId)
    {
        this.postgres = postgres;
        Factory = factory;
        Operator = operation;
        Admin = admin;
        CompanyId = companyId;
    }

    public SipatOnlineApiFactory Factory { get; }

    public Guid CompanyId { get; }

    /// <summary>The operation; its calls to the company's administration go with the company (see StatusOf).</summary>
    public HttpClient Operator { get; }

    public HttpClient Admin { get; }

    public Guid AdminId { get; private set; }

    public Guid OtherAdminId { get; private set; }

    public Guid PersonId { get; private set; }

    public static async Task<LevelsScenario> StartAsync()
    {
        var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        var factory = new SipatOnlineApiFactory(postgres.GetConnectionString(), true);
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        var operation = Client(factory, "ops.localhost");
        await LoginAsync(operation, "platform-operator", "PlatformPassword123", true);
        var created = await SendAsync(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("levels", "Empresa dos Níveis", "admin", "Ana Silva", Password, "Diamante"));
        var companyId = created.GetProperty("id").GetGuid();
        var other = await SendAsync(operation, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(companyId, "outro", "Bruno Lima", Password, "ClientAdmin"));
        var person = await SendAsync(operation, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(companyId, "pessoa", "Carla Dias", Password, "Participant"));

        var admin = Client(factory, "levels.localhost");
        await LoginAsync(admin, "admin", Password);
        var scenario = new LevelsScenario(postgres, factory, operation, admin, companyId)
        {
            OtherAdminId = other.GetProperty("id").GetGuid(),
            PersonId = person.GetProperty("id").GetGuid()
        };
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            scenario.AdminId = await db.Users.Where(user => user.TenantId == companyId && user.NormalizedEmployeeIdentifier == "ADMIN").Select(user => user.Id).SingleAsync();
        }

        return scenario;
    }

    public async Task<(string DisplayName, bool IsActive)> AccountAsync(Guid id)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Users.AsNoTracking().SingleAsync(user => user.Id == id);
        return (account.DisplayName, account.IsActive);
    }

    public async Task<HttpStatusCode> StatusOf(HttpClient client, HttpMethod method, string path, object body, bool inside = true)
    {
        using var response = await RespondAsync(client, method, path, body, inside && client == Operator ? CompanyId : null);
        return response.StatusCode;
    }

    public async ValueTask DisposeAsync()
    {
        Operator.Dispose();
        Admin.Dispose();
        await Factory.DisposeAsync();
        await postgres.DisposeAsync();
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string path, object body)
    {
        using var response = await RespondAsync(client, method, path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {path}: {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> RespondAsync(HttpClient client, HttpMethod method, string path, object body, Guid? companyId = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (companyId is { } company) request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, company.ToString());
        return await client.SendAsync(request);
    }

    private static async Task LoginAsync(HttpClient client, string login, string password, bool platform = false)
    {
        using var response = await RespondAsync(client, HttpMethod.Post, platform ? "/api/platform/identity/login" : "/api/identity/login", new LoginRequest(login, password));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        client.DefaultRequestHeaders.Add("Cookie", response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith("__Host-SipatOnline.Auth=", StringComparison.Ordinal)).Split(';', 2)[0]);
    }

    private static HttpClient Client(SipatOnlineApiFactory factory, string host) =>
        factory.CreateClient(new() { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });
}
