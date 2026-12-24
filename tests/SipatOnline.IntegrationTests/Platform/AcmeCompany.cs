using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// "Acme Health", a company the operation has just made, with its administrator and two participants: one will receive a
/// training and the other never does. The operation stays signed in.
/// </summary>
internal sealed class AcmeCompany : IAsyncDisposable
{
    private readonly TestDatabase database;

    private AcmeCompany(TestDatabase database, SipatOnlineApiFactory api, HttpClient operation) =>
        (this.database, Api, Operation) = (database, api, operation);

    public SipatOnlineApiFactory Api { get; }

    public HttpClient Operation { get; }

    public Guid Id { get; private set; }

    /// <summary>acme-participant, "Participante de demonstração".</summary>
    public Guid ParticipantId { get; private set; }

    public static async Task<AcmeCompany> StartAsync()
    {
        var database = await TestDatabase.CreateAsync();
        var api = new SipatOnlineApiFactory(database.ConnectionString);
        await using (var scope = api.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        var acme = new AcmeCompany(database, api, Client(api, "ops.localhost"));
        await acme.SendAsync(HttpMethod.Post, "/api/platform/identity/login",
            new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        // a plan that builds its own trainings: on Bronze only the operation does
        var company = await acme.SendAsync(HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("acme-health", "Acme Health", "acme-admin", "Acme Administrator", "ClientAdminPass123", "Prata"), HttpStatusCode.Created);
        acme.Id = company.GetProperty("id").GetGuid();
        acme.ParticipantId = await acme.AddAsync("acme-participant", "Participante de demonstração");
        await acme.AddAsync("acme-unassigned", "Sem treinamento");
        return acme;
    }

    /// <summary>The page of the company's portal, or of the operation's, with nobody signed in.</summary>
    public HttpClient Visitor(string address = "acme-health.localhost") => Client(Api, address);

    /// <summary>Someone of the company, signed in to its portal.</summary>
    public async Task<HttpClient> SignInAsync(string login, string password)
    {
        var client = Visitor();
        await TrainingAudienceScenario.SendAs(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, password), HttpStatusCode.NoContent);
        return client;
    }

    /// <summary>What the operation asks for, with the token, as its page does.</summary>
    public Task<JsonElement> SendAsync(HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        TrainingAudienceScenario.SendAs(Operation, method, path, body, expected);

    public async Task<HttpStatusCode> StatusAsync(string path)
    {
        using var response = await Operation.GetAsync(path);
        return response.StatusCode;
    }

    /// <summary>A page of the people of the company, as the operation sees them.</summary>
    public async Task<CompanyEmployeesResponse> EmployeesAsync(string filters = "") =>
        (await Operation.GetFromJsonAsync<CompanyEmployeesResponse>($"/api/platform/companies/{Id:D}/employees?{filters}"))!;

    /// <summary>A page of the people of every company.</summary>
    public async Task<Page<PlatformUserSummary>> UsersAsync(string filters) =>
        (await Operation.GetFromJsonAsync<Page<PlatformUserSummary>>($"/api/platform/users?{filters}"))!;

    /// <summary>The administrator gives a training of two days, one video each, to the unit of the participant only; answers what the days became.</summary>
    public async Task<Guid[]> DeliverTwoDaysAsync()
    {
        using var administrator = await SignInAsync("acme-admin", "ClientAdminPass123");
        var registry = await TrainingAudienceScenario.SendAs(administrator, HttpMethod.Post, "/api/admin/registry/units", new { names = new[] { "Matriz" } });
        var unitId = registry.GetProperty("units")[0].GetProperty("id").GetGuid();
        await TrainingAudienceScenario.SendAs(administrator, HttpMethod.Put, "/api/admin/users/placement",
            new { userIds = new[] { ParticipantId }, field = "unit", valueId = unitId });
        var sipatId = await LaunchedTraining.CreateAsync(administrator, "SIPAT de demonstração", TrainingAudienceScenario.Targets([(unitId, null)]));
        await LaunchedTraining.SaveAsync(administrator, sipatId,
            LaunchedTraining.Day("Dia 1", [await LaunchedTraining.AddVideoAsync(Api.Services, "Vídeo de demonstração", 5055)]),
            LaunchedTraining.Day("Dia 2", [await LaunchedTraining.AddVideoAsync(Api.Services, "Vídeo complementar", 7000)]));
        await LaunchedTraining.LaunchAsync(administrator, sipatId);
        return await LaunchedTraining.TracksAsync(Api.Services, sipatId);
    }

    public async ValueTask DisposeAsync()
    {
        Operation.Dispose();
        await Api.DisposeAsync();
        await database.DisposeAsync();
    }

    private async Task<Guid> AddAsync(string login, string name)
    {
        var created = await SendAsync(HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(Id, login, name, "DemoParticipantPass123", "Participant"), HttpStatusCode.Created);
        Assert.Equal(Id, created.GetProperty("tenantId").GetGuid());
        return created.GetProperty("id").GetGuid();
    }

    private static HttpClient Client(SipatOnlineApiFactory api, string address) =>
        api.CreateClient(new() { BaseAddress = new Uri($"https://{address}"), AllowAutoRedirect = false });
}
