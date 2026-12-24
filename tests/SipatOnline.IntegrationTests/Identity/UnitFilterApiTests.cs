using System.Net.Http.Json;
using System.Text.Json;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>With a unit chosen at the top, the pages of the company ask the server for the people of that unit only.</summary>
public sealed class UnitFilterApiTests
{
    [DockerFact]
    public async Task People_progress_and_profiles_come_for_one_unit_when_it_is_asked_for()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var saoPaulo = await company.UnitAsync("São Paulo");
        var rio = await company.UnitAsync("Rio de Janeiro");
        var ana = await company.PersonAsync("ana", saoPaulo);
        var bruno = await company.PersonAsync("bruno", saoPaulo);
        var bia = await company.PersonAsync("bia", rio);
        var caio = await company.PersonAsync("caio");
        var training = await company.TrainingAsync("SIPAT geral");
        await company.LaunchAsync(training);

        var people = await company.Get($"/api/admin/users/participants?unitId={saoPaulo}&limit=100");
        var progress = await company.Get($"/api/admin/learning/participation?unitId={saoPaulo}");
        var profiles = await company.Get($"/api/admin/users/participants/profiles?unitId={saoPaulo}");

        Guid[] ofSaoPaulo = [ana, bruno];
        Assert.Equal(2, people.GetProperty("totalCount").GetInt32());
        Assert.Equal(ofSaoPaulo.Order(), people.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Order());
        // two days each, and nobody of another unit
        Assert.Equal(4, progress.GetArrayLength());
        Assert.All(progress.EnumerateArray(), row => Assert.Contains(row.GetProperty("participantId").GetGuid(), ofSaoPaulo));
        // the table the screens ask for: each person and each day once, and the same rows pointing at them
        var table = await company.Get($"/api/admin/learning/participation?unitId={saoPaulo}&table=true");
        Assert.Equal((2, 2), (table.GetProperty("people").GetArrayLength(), table.GetProperty("days").GetArrayLength()));
        Guid[] Pointed(string column, string list, string id) =>
            [.. table.GetProperty("rows").GetProperty(column).EnumerateArray().Select(place => table.GetProperty(list)[place.GetInt32()].GetProperty(id).GetGuid())];
        Assert.Equal(progress.EnumerateArray().Select(row => row.GetProperty("participantId").GetGuid()), Pointed("person", "people", "participantId"));
        Assert.Equal(progress.EnumerateArray().Select(row => row.GetProperty("trackId").GetGuid()), Pointed("day", "days", "trackId"));
        Assert.Equal(ofSaoPaulo.Order(), profiles.EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Order());

        // without a unit, everyone comes, as before
        var everyone = (await company.Get("/api/admin/users/participants/profiles")).EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        Assert.Contains(bia, everyone);
        Assert.Contains(caio, everyone);
        var allProgress = (await company.Get("/api/admin/learning/participation")).EnumerateArray().Select(row => row.GetProperty("participantId").GetGuid()).ToHashSet();
        Assert.Contains(bia, allProgress);
        Assert.True((await company.Get("/api/admin/users/participants?limit=100")).GetProperty("totalCount").GetInt32() >= 4);
    }

    [DockerFact]
    public async Task Who_has_no_unit_comes_apart_and_never_under_a_unit()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var saoPaulo = await company.UnitAsync("São Paulo");
        var ana = await company.PersonAsync("ana", saoPaulo);
        var caio = await company.PersonAsync("caio");
        // the administrator is a collaborator like any other, and until someone gives them a unit they have none
        var root = await company.RootAsync();
        var training = await company.TrainingAsync("SIPAT geral");
        await company.LaunchAsync(training);

        var people = await company.Get("/api/admin/users/participants?unplaced=true&limit=100");
        Guid[] unplaced = [caio, root];
        Assert.Equal(unplaced.Order(), people.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Order());
        Assert.Equal(unplaced.Order(), (await company.Get("/api/admin/users/participants/profiles?unplaced=true")).EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Order());
        var progress = (await company.Get("/api/admin/learning/participation?unplaced=true")).EnumerateArray().Select(row => row.GetProperty("participantId").GetGuid()).ToHashSet();
        Assert.Contains(caio, progress);
        Assert.DoesNotContain(ana, progress);
        Assert.DoesNotContain(caio, (await company.Get($"/api/admin/learning/participation?unitId={saoPaulo}")).EnumerateArray().Select(row => row.GetProperty("participantId").GetGuid()));

        var registry = await company.Get("/api/admin/registry");
        Assert.Equal(3, registry.GetProperty("people").GetInt32());
        Assert.Equal(2, registry.GetProperty("unplaced").GetInt32());
        await company.Send(HttpMethod.Put, "/api/admin/users/placement", new { userIds = new[] { root }, field = "unit", valueId = saoPaulo });
        Assert.Equal(1, (await company.Get("/api/admin/registry")).GetProperty("unplaced").GetInt32());

        // who was taken out of the company is of no number any more
        await company.Send(HttpMethod.Put, $"/api/admin/users/{ana}/status", new { isActive = false });
        await company.Send(HttpMethod.Put, $"/api/admin/users/{caio}/status", new { isActive = false });
        registry = await company.Get("/api/admin/registry");
        Assert.Equal(0, registry.GetProperty("unplaced").GetInt32());
        Assert.Equal(1, registry.GetProperty("units").EnumerateArray().Single().GetProperty("peopleCount").GetInt32());
    }

    [DockerFact]
    public async Task The_operation_reads_the_people_of_a_company_by_unit_too()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var saoPaulo = await company.UnitAsync("São Paulo");
        await company.PersonAsync("ana", saoPaulo, await company.SectorAsync("RH"));
        await company.PersonAsync("caio");
        using var operation = await company.OperationAsync();
        var list = $"/api/platform/companies/{SipatOnlineApiFactory.DefaultTenantId:D}/employees";

        async Task<(string? Login, string? Level, string? Unit, string? Sector)[]> People(string query) =>
            (await operation.GetFromJsonAsync<JsonElement>(list + query)).GetProperty("items").EnumerateArray()
                .Select(item => (item.GetProperty("loginIdentifier").GetString(), item.GetProperty("level").GetString(),
                    item.GetProperty("unitName").GetString(), item.GetProperty("sectorName").GetString())).ToArray();

        (string?, string?, string?, string?) ana = ("ana", "Collaborator", "São Paulo", "RH"), caio = ("caio", "Collaborator", null, null),
            root = ("admin-root", "Administrator", null, null);
        Assert.Equal([ana, caio, root], (await People(string.Empty)).OrderBy(item => item.Login == "admin-root").ThenBy(item => item.Login));
        Assert.Equal([ana], await People($"?unitId={saoPaulo}"));
        Assert.Equal([caio, root], (await People("?unplaced=true")).OrderBy(item => item.Login == "admin-root"));
    }

    [DockerFact]
    public async Task A_company_without_units_has_nobody_to_place()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        await company.PersonAsync("caio");

        var registry = await company.Get("/api/admin/registry");
        Assert.Equal(2, registry.GetProperty("people").GetInt32());
        Assert.Equal(0, registry.GetProperty("unplaced").GetInt32());
    }

    [DockerFact]
    public async Task A_unit_of_another_company_brings_nobody()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var saoPaulo = await company.UnitAsync("São Paulo");
        await company.PersonAsync("ana", saoPaulo);

        var stranger = Guid.NewGuid();
        Assert.Equal(0, (await company.Get($"/api/admin/users/participants?unitId={stranger}")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await company.Get($"/api/admin/learning/participation?unitId={stranger}")).GetArrayLength());
        Assert.Equal(0, (await company.Get($"/api/admin/users/participants/profiles?unitId={stranger}")).GetArrayLength());
    }
}
