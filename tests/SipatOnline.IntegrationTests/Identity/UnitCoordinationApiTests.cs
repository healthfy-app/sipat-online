using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>How the coordination of a unit is given, changed and taken, by whom, and what stays written about it.</summary>
public sealed class UnitCoordinationApiTests
{
    [DockerFact]
    public async Task ItIsGivenChangedAndTakenAtOnce_AndTheHistorySaysIt()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var (vilaVelha, serra) = (await company.UnitAsync("Vila Velha"), await company.UnitAsync("Serra"));
        var maria = await company.PersonAsync("maria", vilaVelha);
        var joao = await company.PersonAsync("joao", serra);
        await company.PersonAsync("ana", serra);
        var root = await company.RootAsync();
        using var client = await SignInAsync(company, "maria");
        Assert.Equal("Collaborator", (await GetAsync(client, "/api/identity/session")).GetProperty("level").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users/participants")).StatusCode);

        // given while they are in: the next time they open the portal it is there, without signing in again
        await SetAsync(company, maria, [vilaVelha, serra]);
        var session = await GetAsync(client, "/api/identity/session");
        Assert.Equal("Coordinator", session.GetProperty("level").GetString());
        Assert.Equal(["Serra", "Vila Velha"], session.GetProperty("coordinates").EnumerateArray().Select(item => item.GetProperty("name").GetString()));
        Assert.Equal((true, false, false), (Can(session, "manage"), Can(session, "wholeCompany"), Can(session, "delegate")));
        Assert.Equal(3, (await GetAsync(client, "/api/admin/users/participants")).GetProperty("totalCount").GetInt32());
        Assert.Equal(["Serra", "Vila Velha"], (await GetAsync(client, "/api/profile")).GetProperty("coordinates").EnumerateArray().Select(item => item.GetString()));

        // a unit taken is out of reach in the very next call, with the same session
        await SetAsync(company, maria, [vilaVelha]);
        Assert.Equal([maria], (await GetAsync(client, "/api/admin/users/participants")).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));

        // the team, as the administration sees it
        var team = await company.Get("/api/admin/team");
        Assert.Equal([root], team.GetProperty("administrators").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        Assert.False(team.GetProperty("appoints").GetBoolean());
        var units = team.GetProperty("units").EnumerateArray().ToDictionary(item => item.GetProperty("name").GetString()!);
        Assert.Equal((1, 1), (units["Vila Velha"].GetProperty("people").GetInt32(), units["Vila Velha"].GetProperty("coordinators").GetArrayLength()));
        Assert.Equal((2, 0), (units["Serra"].GetProperty("people").GetInt32(), units["Serra"].GetProperty("coordinators").GetArrayLength()));
        var history = team.GetProperty("history").EnumerateArray().Select(item => (item.GetProperty("what").GetString(), item.GetProperty("whose").GetString(), item.GetProperty("unit").GetString())).ToArray();
        Assert.Equal(("unit.removed", "maria", "Serra"), history[0]);
        Assert.Equal([("unit.given", "maria", "Serra"), ("unit.given", "maria", "Vila Velha")], history[1..].Order());

        // none left: nothing is reached any more, and the sessions of that level end
        await SetAsync(company, maria, []);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users/participants")).StatusCode);

        // who may not coordinate, and what is not a unit of the company
        await SetAsync(company, root, [serra], HttpStatusCode.Conflict);
        await SetAsync(company, joao, [Guid.NewGuid()], HttpStatusCode.BadRequest);
        await SetAsync(company, Guid.NewGuid(), [serra], HttpStatusCode.NotFound);
        await company.Send(HttpMethod.Put, $"/api/admin/users/{joao}/status", new { isActive = false });
        await SetAsync(company, joao, [serra], HttpStatusCode.Conflict);

        static bool Can(JsonElement session, string what) => session.GetProperty("can").GetProperty(what).GetBoolean();
    }

    [DockerFact]
    public async Task ManyAtOnce_EachOfTheirOwnUnit_AndWhoCannotIsLeftOutWithTheReason()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var (vilaVelha, serra) = (await company.UnitAsync("Vila Velha"), await company.UnitAsync("Serra"));
        var maria = await company.PersonAsync("maria", vilaVelha);
        var joao = await company.PersonAsync("joao", serra);
        var solta = await company.PersonAsync("solta");
        var parado = await company.PersonAsync("parado", serra);
        await company.Send(HttpMethod.Put, $"/api/admin/users/{parado}/status", new { isActive = false });
        var root = await company.RootAsync();

        var own = await company.Send(HttpMethod.Post, "/api/admin/users/coordination", new { userIds = new[] { maria, joao, solta, parado, root }, own = true });
        Assert.Equal(2, own.GetProperty("delegated").GetInt32());
        Assert.Equal([("admin", "Já alcança a empresa inteira."), ("parado", "Está sem acesso."), ("solta", "Está sem unidade.")],
            own.GetProperty("kept").EnumerateArray().Select(item => (item.GetProperty("id").GetGuid() == root ? "admin" : item.GetProperty("name").GetString()!, item.GetProperty("reason").GetString()!)).Order());
        Assert.Equal([(joao, serra), (maria, vilaVelha)], (await CoordinationsAsync(company)).OrderBy(row => row.User == maria));

        // on top of what each one has; the same again changes nothing
        await company.Send(HttpMethod.Post, "/api/admin/users/coordination", new { userIds = new[] { maria, solta }, unitIds = new[] { serra, vilaVelha } });
        await company.Send(HttpMethod.Post, "/api/admin/users/coordination", new { userIds = new[] { maria, solta }, unitIds = new[] { serra } });
        Assert.Equal(5, (await CoordinationsAsync(company)).Count);
        await company.Send(HttpMethod.Post, "/api/admin/users/coordination", new { userIds = new[] { maria } }, HttpStatusCode.BadRequest);
        await company.Send(HttpMethod.Post, "/api/admin/users/coordination", new { userIds = Array.Empty<Guid>(), own = true }, HttpStatusCode.BadRequest);
    }

    [DockerFact]
    public async Task ItGoesAwayWithTheAccessTheUnitAndThePromotion_AndDoesNotFollowWhoChangesUnit()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var (vilaVelha, serra, cariacica) = (await company.UnitAsync("Vila Velha"), await company.UnitAsync("Serra"), await company.UnitAsync("Cariacica"));
        var maria = await company.PersonAsync("maria", vilaVelha);
        var joao = await company.PersonAsync("joao", vilaVelha);
        var ana = await company.PersonAsync("ana", vilaVelha);
        var bia = await company.PersonAsync("bia", vilaVelha);
        foreach (var person in new[] { maria, joao, ana, bia }) await SetAsync(company, person, [vilaVelha]);

        // who changes unit keeps what they coordinate, and the answer says so for the page to ask
        var moved = await company.Send(HttpMethod.Put, $"/api/admin/users/{maria}/profile", new { unitId = serra });
        Assert.Equal(["Vila Velha"], moved.GetProperty("moved").GetProperty("coordinates").EnumerateArray().Select(item => item.GetProperty("name").GetString()));
        var placed = await company.Send(HttpMethod.Put, "/api/admin/users/placement", new { userIds = new[] { ana }, field = "unit", valueId = serra });
        Assert.Equal("ana", Assert.Single(placed.GetProperty("coordinators").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(4, (await CoordinationsAsync(company)).Count);

        // without access they coordinate nothing, and coming back they come back as collaborators
        await company.Send(HttpMethod.Put, $"/api/admin/users/{maria}/status", new { isActive = false });
        await company.Send(HttpMethod.Put, $"/api/admin/users/{maria}/status", new { isActive = true });
        await company.Send(HttpMethod.Post, "/api/admin/users/delete", new { userIds = new[] { joao } });
        Assert.Equal([ana, bia], (await CoordinationsAsync(company)).Select(row => row.User).OrderBy(id => id == bia));

        // the operation makes one of them an administrator: they reach everything, and coordinate nothing
        using var operation = await company.OperationAsync();
        await CoordinatorScenario.SendAsync(operation, HttpMethod.Put, $"/api/admin/users/{ana}/administrator", null, HttpStatusCode.NoContent, SipatOnlineApiFactory.DefaultTenantId);
        await CoordinatorScenario.SendAsync(operation, HttpMethod.Put, $"/api/admin/users/{ana}/administrator", null, HttpStatusCode.Conflict, SipatOnlineApiFactory.DefaultTenantId);
        Assert.Equal([bia], (await CoordinationsAsync(company)).Select(row => row.User));

        // a unit that is erased takes it along; one only put away, with people in it, keeps its coordinator
        await SetAsync(company, bia, [vilaVelha, cariacica]);
        await DeleteAsync(company, $"/api/admin/registry/units/{cariacica}");
        await DeleteAsync(company, $"/api/admin/registry/units/{vilaVelha}");
        Assert.Equal([(bia, vilaVelha)], await CoordinationsAsync(company));
        var team = await company.Get("/api/admin/team");
        Assert.Contains(team.GetProperty("history").EnumerateArray(), item => item.GetProperty("what").GetString() == "unit.removed" && item.GetProperty("unit").GetString() == "Unidade excluída");
        Assert.Contains(team.GetProperty("history").EnumerateArray(), item => item.GetProperty("what").GetString() == "admin.given" && item.GetProperty("by").GetString() == "Equipe SIPAT Online");
    }

    private static Task<JsonElement> SetAsync(TrainingAudienceScenario company, Guid person, Guid[] unitIds, HttpStatusCode expected = HttpStatusCode.OK) =>
        company.Send(HttpMethod.Put, $"/api/admin/users/{person}/coordination", new { unitIds }, expected);

    private static Task<JsonElement> DeleteAsync(TrainingAudienceScenario company, string path) => company.Send(HttpMethod.Delete, path, new { });

    private static async Task<IReadOnlyList<(Guid User, Guid Unit)>> CoordinationsAsync(TrainingAudienceScenario company)
    {
        await using var scope = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.CreateAsyncScope(company.Factory.Services);
        var db = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<PlatformDbContext>(scope.ServiceProvider);
        return (await db.UnitCoordinators.AsNoTracking().OrderBy(item => item.CreatedAt).ToListAsync()).Select(item => (item.UserId, item.UnitId)).ToArray();
    }

    private static async Task<HttpClient> SignInAsync(TrainingAudienceScenario company, string login)
    {
        var client = company.Factory.CreateClient(new() { BaseAddress = new Uri("https://integration-test.localhost"), AllowAutoRedirect = false });
        await CoordinatorScenario.SendAsync(client, HttpMethod.Post, "/api/identity/login", new SipatOnline.Identity.Endpoints.Sessions.LoginRequest(login, CoordinatorScenario.Password), HttpStatusCode.NoContent);
        return client;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
