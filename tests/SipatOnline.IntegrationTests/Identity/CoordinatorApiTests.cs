using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>What a coordinator does inside their fence: take care of the people, the trainings, the entry and the conversation of their unit.</summary>
public sealed class CoordinatorApiTests
{
    [DockerFact]
    public async Task ThePeopleOfTheirUnitAreTheirsToTakeCareOf()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        var people = (await scenario.GetAsync("/api/admin/users/participants?limit=100")).GetProperty("items").EnumerateArray()
            .ToDictionary(item => item.GetProperty("id").GetGuid(), item => (item.GetProperty("level").GetString(), item.GetProperty("power").GetString()));
        Assert.Equal(2, people.Count);
        Assert.Equal(("Collaborator", "Account"), people[scenario.Vera]);
        Assert.Equal(("Coordinator", "See"), people[scenario.CidaId]);

        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{scenario.Vera}/display-name", new { displayName = "Vera Lima" });
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{scenario.Vera}/password", new { newPassword = "OutraSenha123" }, HttpStatusCode.NoContent);
        var production = (await scenario.GetAsync("/api/admin/registry")).GetProperty("sectors")[0].GetProperty("id").GetGuid();
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{scenario.Vera}/profile", new { registrationNumber = "100", unitId = scenario.VilaVelha, sectorId = production });

        // the sectors of the unit are theirs to make; a name the company put away is not theirs to bring back
        var sectors = $"/api/admin/registry/units/{scenario.VilaVelha}/sectors";
        await scenario.SendAsync(HttpMethod.Post, sectors, new { names = new[] { "Almoxarifado" } });
        var storeroom = await scenario.QueryAsync(db => db.CompanySectors.Where(sector => sector.Name == "Almoxarifado").Select(sector => sector.Id).SingleAsync());
        await scenario.SendAsync(HttpMethod.Delete, $"{sectors}/{storeroom}", null);
        await scenario.Company.Send(HttpMethod.Put, $"/api/admin/registry/sectors/{storeroom}", new { isActive = false });
        await scenario.SendAsync(HttpMethod.Post, sectors, new { names = new[] { "Almoxarifado" } }, HttpStatusCode.BadRequest);

        // the sheet: who comes without a unit goes into theirs, and a login of someone out of reach says nothing of whose it is
        var imported = await scenario.SendAsync(HttpMethod.Post, "/api/admin/users/import", new
        {
            dryRun = false,
            rows = new object[]
            {
                new { row = 2, name = "Novo Colaborador", login = "novo", password = "SenhaInicial123" },
                new { row = 3, name = "Outro Colaborador", login = "outro", unit = "vila velha", sector = "Setor Novo", password = "SenhaInicial123" },
                new { row = 4, name = "Qualquer Um", login = $"{CoordinatorScenario.Hidden}.sergio" }
            }
        });
        Assert.Equal((2, 0), (imported.GetProperty("created").GetInt32(), imported.GetProperty("unplaced").GetInt32()));
        Assert.Equal("Esse login já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.",
            imported.GetProperty("rejected")[0].GetProperty("message").GetString());
        var novo = await scenario.QueryAsync(db => db.Users.AsNoTracking().SingleAsync(user => user.EmployeeIdentifier == "novo"));
        Assert.Equal(scenario.VilaVelha, novo.UnitId);

        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{novo.Id}/status", new { isActive = false });
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{novo.Id}/status", new { isActive = true });
        var deleted = await scenario.SendAsync(HttpMethod.Post, "/api/admin/users/delete", new { userIds = new[] { novo.Id, scenario.CidaId } });
        Assert.Equal(1, deleted.GetProperty("deleted").GetInt32());
        Assert.Equal("cida", Assert.Single(deleted.GetProperty("kept").EnumerateArray()).GetProperty("name").GetString());

        // the number the company bought is the administration's: full, they only read that it is
        await scenario.QueryAsync(db => db.Tenants.ExecuteUpdateAsync(set => set.SetProperty(item => item.MaxPeople, 1)));
        var full = await scenario.SendAsync(HttpMethod.Put, $"/api/admin/users/{novo.Id}/status", new { isActive = true }, HttpStatusCode.Conflict);
        Assert.Equal("A empresa chegou ao limite de acessos. Fale com o administrador.", full.GetProperty("detail").GetString());
        Assert.Equal(JsonValueKind.Null, (await scenario.GetAsync("/api/admin/registry")).GetProperty("maxPeople").ValueKind);
    }

    [DockerFact]
    public async Task TheTrainingsOfTheirUnitAreTheirsToBuild()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        var plans = (await scenario.GetAsync("/api/admin/sipat-plans")).EnumerateArray().ToDictionary(item => item.GetProperty("sipatEventId").GetGuid());
        Assert.Equal(new[] { scenario.Own, scenario.Everyones, scenario.Both }.Order(), plans.Keys.Order());
        Assert.Equal([scenario.Own], plans.Where(item => item.Value.GetProperty("own").GetBoolean()).Select(item => item.Key));
        // of one that is also of others, they read only the groups that are theirs
        Assert.Equal([scenario.VilaVelha], plans[scenario.Both].GetProperty("targets").EnumerateArray().Select(item => item.GetProperty("unitId").GetGuid()));
        await scenario.GetAsync($"/api/admin/sipats/{scenario.Everyones}/plan");

        // a new one is born for their unit, and is built, published and ended by them
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        object Data(string title) => new { title, startsAt = start, endsAt = start.AddDays(5), targets = new[] { new { unitId = scenario.VilaVelha } } };
        var created = (await scenario.SendAsync(HttpMethod.Post, "/api/admin/sipats", Data("Integração"), HttpStatusCode.Created)).GetProperty("id").GetGuid();
        // the same days as the company's, in a draft of theirs
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/sipats/{created}/plan/copy-from/{scenario.Everyones}", null);
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/sipats/{created}/plan/launch", null);
        Assert.Equal([scenario.CidaId, scenario.Vera], (await scenario.QueryAsync(db => db.LearningAssignments.AsNoTracking()
            .Where(item => db.LearningTracks.Any(track => track.Id == item.TrackId && track.SipatEventId == created)).Select(item => item.ParticipantId).Distinct().ToListAsync()))
            .OrderBy(id => id == scenario.Vera));
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/sipats/{created}", Data("Integração 2026"));
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/sipats/{created}/cancel", null);
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/sipats/{created}/reactivate", null);

        // the audience says whose it is, not who made it: wider, they only see it; narrow again, it is theirs again
        await scenario.Company.AudienceAsync(created, [(scenario.VilaVelha, null), (scenario.Serra, null)]);
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/sipats/{created}", Data("Trocado"), HttpStatusCode.Forbidden);
        Assert.False((await scenario.GetAsync($"/api/admin/training-editor/sipats/{created}")).GetProperty("access").GetProperty("editGrid").GetBoolean());
        await scenario.Company.AudienceAsync(created, [(scenario.VilaVelha, null)]);
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/sipats/{created}", Data("Integração"));
        Assert.True((await scenario.GetAsync($"/api/admin/training-editor/sipats/{created}")).GetProperty("access").GetProperty("editGrid").GetBoolean());

        // a game they made is theirs while it is only in trainings of theirs; the company's they use and copy
        const string games = "/api/admin/training-editor/modules";
        Assert.False((await scenario.GetAsync(games)).EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == scenario.Game).GetProperty("canChange").GetBoolean());
        await scenario.SendAsync(HttpMethod.Post, $"{games}/{scenario.Game}/duplicate", null, HttpStatusCode.Created);
        var game = (await scenario.SendAsync(HttpMethod.Post, games, CoordinatorScenario.Quiz("Meu jogo"), HttpStatusCode.Created)).GetProperty("id").GetGuid();
        await scenario.SendAsync(HttpMethod.Put, $"{games}/{game}", CoordinatorScenario.Quiz("Meu jogo, de novo"));
        var course = await scenario.CourseAsync(scenario.Theirs);
        await scenario.Company.Send(HttpMethod.Put, $"/api/admin/training-editor/courses/{course}/modules", new { items = new[] { new { moduleId = game, afterVideoCount = 0 } } });
        await scenario.SendAsync(HttpMethod.Put, $"{games}/{game}", CoordinatorScenario.Quiz("Trocado"), HttpStatusCode.Forbidden);
    }

    [DockerFact]
    public async Task WhoComesInAndWhatTheirPeopleSayIsTheirsToAnswer()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();

        // the queue: Paulo, whose name on the HR list is another, which they are not told
        Assert.Equal(1, (await scenario.GetAsync("/api/admin/signup/waiting")).GetProperty("waiting").GetInt32());
        var paulo = Assert.Single((await scenario.GetAsync("/api/admin/signup/requests")).GetProperty("items").EnumerateArray());
        Assert.Equal(["other_name"], paulo.GetProperty("alerts").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(JsonValueKind.Null, paulo.GetProperty("listName").ValueKind);
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/signup/requests/{scenario.Paulo}", new { name = "Paulo da Vila", registration = "9004", unitId = scenario.VilaVelha }, HttpStatusCode.NoContent);
        await scenario.SendAsync(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { scenario.Paulo } });
        Assert.Equal(scenario.VilaVelha, await scenario.QueryAsync(db => db.Users.Where(user => user.EmployeeIdentifier == "9004").Select(user => user.UnitId).SingleAsync()));
        // "não é da minha unidade": only the administration still sees them
        await scenario.QueryAsync(db => db.SignupRequests.Where(item => item.Id == scenario.Request).ExecuteUpdateAsync(set => set.SetProperty(item => item.UnitId, scenario.VilaVelha)));
        await scenario.SendAsync(HttpMethod.Post, "/api/admin/signup/requests/not-mine", new { ids = new[] { scenario.Request } });
        Assert.Equal(0, (await scenario.GetAsync("/api/admin/signup/waiting")).GetProperty("waiting").GetInt32());
        Assert.Equal(2, (await scenario.Company.Get("/api/admin/signup/waiting")).GetProperty("waiting").GetInt32());

        // the links: of their unit, and nobody comes in by one without someone deciding
        var link = await scenario.SendAsync(HttpMethod.Post, "/api/admin/signup/links", CoordinatorScenario.SignupLink("Vila Velha", scenario.VilaVelha));
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/signup/links/{link.GetProperty("id").GetGuid()}/key", null);
        var desk = await scenario.GetAsync("/api/admin/signup");
        Assert.Equal("Vila Velha", Assert.Single(desk.GetProperty("links").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null, 0), (desk.GetProperty("door").ValueKind, desk.GetProperty("maxPeople").ValueKind, desk.GetProperty("rosterTotal").GetInt32()));

        // the comments: Vera's, with the answer of the company, which is the company's whoever gave it
        var comment = Assert.Single((await scenario.GetAsync("/api/admin/comments?view=all")).GetProperty("items").EnumerateArray());
        Assert.Equal(scenario.VerasComment, comment.GetProperty("id").GetInt64());
        var official = Assert.Single(comment.GetProperty("replies").EnumerateArray());
        Assert.Equal(("Administração", Guid.Empty), (official.GetProperty("author").GetString(), official.GetProperty("authorId").GetGuid()));
        Assert.Equal((true, true, false, false), (comment.GetProperty("mayModerate").GetBoolean(), comment.GetProperty("mayMute").GetBoolean(),
            official.GetProperty("mayModerate").GetBoolean(), official.GetProperty("mayMute").GetBoolean()));
        Assert.Equal(0, (await scenario.GetAsync("/api/admin/comments/attention")).GetProperty("reported").GetInt32());
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/comments/{scenario.VerasComment}/replies", new { text = "Obrigada pela pergunta" });
        var answer = await scenario.QueryAsync(db => db.VideoComments.AsNoTracking().SingleAsync(item => item.AuthorId == scenario.CidaId));
        Assert.True(answer.FromCompany);
        // what they wrote is theirs to take back, also while they work in a unit that is not one of theirs
        await scenario.QueryAsync(db => db.Users.Where(user => user.Id == scenario.CidaId).ExecuteUpdateAsync(set => set.SetProperty(user => user.UnitId, scenario.Serra)));
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/comments/{answer.Id}/remove", null, HttpStatusCode.NoContent);
        await scenario.QueryAsync(db => db.Users.Where(user => user.Id == scenario.CidaId).ExecuteUpdateAsync(set => set.SetProperty(user => user.UnitId, scenario.VilaVelha)));
        await scenario.SendAsync(HttpMethod.Put, $"/api/admin/comments/muted/{scenario.Vera}", new { muted = true }, HttpStatusCode.NoContent);
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/comments/{scenario.VerasComment}/remove", null, HttpStatusCode.NoContent);

        // the help: Vera's is theirs to answer, and theirs is the administration's
        Assert.Equal(scenario.VerasHelp, Assert.Single((await scenario.GetAsync("/api/admin/help/requests?view=all")).GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
        await scenario.SendAsync(HttpMethod.Post, $"/api/admin/help/requests/{scenario.VerasHelp}/messages", new { text = "Já vejo." });
        await scenario.SendAsync(HttpMethod.Post, "/api/help/requests", new { subject = "outro", text = "Como vejo o relatório?" });
        var mine = (await scenario.Company.Get("/api/admin/help/requests?view=all")).GetProperty("items").EnumerateArray();
        Assert.Contains(mine, item => item.GetProperty("requester").GetString() == "cida");
    }
}
