using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Anyone may ask at the login page of a company, and nobody is in without a person who lets them.
/// </summary>
public sealed class SignupAtLoginPageTests : SignupScene
{
    [DockerFact]
    public async Task AtTheLoginPage_AnyoneAsks_AndNobodyIsInWithoutAPerson()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        await scenario.LaunchAsync(await scenario.TrainingAsync("SIPAT", days: 1));
        using var visitor = Visitor(factory);

        // open in every company without anyone turning it on, and it says no more than a link does
        Assert.Equal((true, true), Ways(await GetAsync(visitor, "/api/signup/available")));
        var opening = await SendAsync(visitor, "/api/signup/open", new { door = true });
        Assert.Equal(("Integration Test", "required", "optional", "none"), (opening.GetProperty("company").GetString(), opening.GetProperty("registration").GetString(),
            opening.GetProperty("picture").GetString(), opening.GetProperty("email").GetString()));
        Assert.Equal("Fábrica", opening.GetProperty("units")[0].GetProperty("name").GetString());
        // the operation's address is of no company, and has no door
        using (var operation = Visitor(factory, "ops.localhost"))
        {
            Assert.Equal((false, false), Ways(await GetAsync(operation, "/api/signup/available")));
            Assert.Equal("signup.link.unknown", await CodeAsync(operation, "/api/signup/open", new { door = true }, HttpStatusCode.NotFound));
            Assert.Equal("signup.link.unknown", await CodeAsync(operation, AtDoor("Maria Souza", "1"), HttpStatusCode.NotFound));
        }

        // many people at once at a door nobody had used: each in the line, and one door
        var crowd = await Task.WhenAll(Enumerable.Range(0, 12).Select(index => RegisterAloneAsync(factory, AtDoor("Ana Lima", $"C{index:00}", plant))));
        Assert.All(crowd, status => Assert.Equal(HttpStatusCode.OK, status));
        await ReadAsync(factory, async db => Assert.Equal(12, (await db.SignupLinks.SingleAsync(item => item.AtLogin)).UsedCount));
        Assert.Equal(12, await DoorOfAsync("waiting"));
        var line = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items").EnumerateArray().ToArray();
        Assert.All(line, item => Assert.Equal((true, "Tela de login"), (item.GetProperty("atLogin").GetBoolean(), item.GetProperty("link").GetString())));
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = line.Select(item => item.GetProperty("id").GetGuid()).ToArray() });
        Assert.Equal((0, 0), (await DoorOfAsync("waiting"), await DoorOfAsync("usedCount")));

        // on the HR list as they said, and it still waits: from here nobody is in without a person
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows = new[] { new { row = 2, name = "Maria das Graças Souza", registration = "123" } } });
        await WriteAsync(factory, db => db.SignupLinks.ExecuteUpdateAsync(set => set.SetProperty(item => item.Instant, true)));
        Assert.Equal("signup.unit.invalid", await CodeAsync(visitor, AtDoor("Maria Souza", "123"), HttpStatusCode.BadRequest));
        var receipt = Receipt();
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", AtDoor("Maria Souza", "123", plant, receipt, Jpeg()))).GetProperty("status").GetString());
        Assert.Equal(1, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("123", Password)));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("123", "outra-senha")));
        var maria = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0];
        Assert.Empty(maria.GetProperty("alerts").EnumerateArray());
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(maria.GetProperty("picture").GetString())).StatusCode);
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { maria.GetProperty("id").GetGuid() } });
        // with the name the list has, which is the one of the certificate, and not the one that was typed
        var decided = await SendAsync(visitor, "/api/signup/status", new { receipt });
        Assert.Equal(("approved", "Maria das Graças Souza"), (decided.GetProperty("status").GetString(), decided.GetProperty("name").GetString()));
        using (var signedIn = await SignInAsync(factory, "123", Password))
        {
            Assert.Equal("Collaborator", (await GetAsync(signedIn, "/api/identity/session")).GetProperty("level").GetString());
            Assert.Equal(1, (await GetAsync(signedIn, "/api/learning/tracks")).GetArrayLength());
        }

        // a login that has an owner is told only to who says the owner's name. To who tries numbers it is a login like any
        // other: it waits, the company sees that it has an owner, and letting it in changes nothing
        Assert.Equal("signup.person.exists", await CodeAsync(visitor, AtDoor("Maria Souza", "123", plant), HttpStatusCode.Conflict));
        await SendAsync(visitor, "/api/signup/register", AtDoor("João Pereira", "456", plant));
        var joao = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0].GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { joao } });
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", AtDoor("Carlos Estranho", "456", plant))).GetProperty("status").GetString());
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", AtDoor("Carlos Estranho", "789", plant))).GetProperty("status").GetString());
        var tried = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items").EnumerateArray().Single(item => item.GetProperty("registration").GetString() == "456");
        Assert.Equal(["taken", "off_list"], tried.GetProperty("alerts").EnumerateArray().Select(item => item.GetString()));
        var left = await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { tried.GetProperty("id").GetGuid() } });
        Assert.Equal((0, 1), (left.GetProperty("done").GetInt32(), left.GetProperty("left").GetArrayLength()));
        using (await SignInAsync(factory, "456", Password)) { }

        // it is not one of the links: it has no key to open, to change or to take away
        var id = Guid.Empty;
        await ReadAsync(factory, async db => id = (await db.SignupLinks.SingleAsync(item => item.AtLogin)).Id);
        Assert.Equal(0, (await scenario.Get("/api/admin/signup")).GetProperty("links").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(scenario.Admin, $"/api/admin/signup/links/{id}", Link(new { instant = true }), HttpMethod.Put));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(scenario.Admin, $"/api/admin/signup/links/{id}/key", new { }));
        using (var notALink = await DeleteAsync(scenario.Admin, $"/api/admin/signup/links/{id}")) Assert.Equal(HttpStatusCode.NotFound, notALink.StatusCode);

        // the operation closes it, and the company cannot: also for who already had the form open. Who is waiting stays
        var refused = await scenario.Send(HttpMethod.Put, "/api/admin/signup/door", Door(new { isOpen = false }), HttpStatusCode.Forbidden);
        Assert.Equal("signup.forbidden", refused.GetProperty("code").GetString());
        Assert.Equal((true, true), Ways(await GetAsync(visitor, "/api/signup/available")));
        await DoorAsync(scenario, new { isOpen = false });
        Assert.Equal((false, false), Ways(await GetAsync(visitor, "/api/signup/available")));
        Assert.Equal("signup.door.closed", await CodeAsync(visitor, "/api/signup/open", new { door = true }, HttpStatusCode.Gone));
        Assert.Equal("signup.door.closed", await CodeAsync(visitor, AtDoor("Bia Ramos", "900", plant), HttpStatusCode.Gone));
        Assert.Equal(2, await DoorOfAsync("waiting"));
        // open again showing nothing of the company, and asking something else
        foreach (var bad in new object[] { new { registration = "maybe" }, new { rosterOnly = true, registration = "optional" } })
            await DoorAsync(scenario, bad, HttpStatusCode.BadRequest);
        await DoorAsync(scenario, new { askPlace = false, registration = "none", phone = "required" });
        opening = await SendAsync(visitor, "/api/signup/open", new { door = true });
        Assert.Equal((0, "required"), (opening.GetProperty("units").GetArrayLength(), opening.GetProperty("phone").GetString()));
        Assert.Equal("signup.phone.invalid", await CodeAsync(visitor, AtDoor("Bia Ramos", null, plant), HttpStatusCode.BadRequest));
        var generated = await SendAsync(visitor, "/api/signup/register", new { door = true, receipt = Receipt(), name = "Bia Ramos", phone = "(31) 98765-4321", unitId = plant, password = Password });
        Assert.Equal(("bia.ramos", JsonValueKind.Null), (generated.GetProperty("login").GetString(), generated.GetProperty("unit").ValueKind));
        // only who is on the list gets to ask
        await DoorAsync(scenario, new { rosterOnly = true });
        Assert.Equal("signup.roster.unknown", await CodeAsync(visitor, AtDoor("Fulano Desconhecido", "901", plant), HttpStatusCode.Forbidden));

        // the line has an end, and whoever decides opens room in it
        await DoorAsync(scenario, new { });
        var limit = SignupDoor.WaitingLimit(1);
        await WriteAsync(factory, db => db.Tenants.ExecuteUpdateAsync(set => set.SetProperty(item => item.MaxPeople, 1)));
        await WriteAsync(factory, async db =>
        {
            db.SignupRequests.AddRange(Enumerable.Range(0, limit - 3).Select(index => new SignupRequestEntity
            {
                Id = Guid.NewGuid(),
                TenantId = SipatOnlineApiFactory.DefaultTenantId,
                LinkId = id,
                LinkName = SignupDoor.Name,
                Name = "Fila Cheia",
                NameKey = "FILA CHEIA",
                Login = $"fila{index}",
                NormalizedLogin = $"FILA{index}",
                ReceiptHash = $"fila-{index}",
                CreatedAt = DateTimeOffset.UtcNow
            }));
            await db.SaveChangesAsync();
        });
        Assert.Equal("signup.door.full", await CodeAsync(visitor, AtDoor("Davi Nunes", "902", plant), HttpStatusCode.Conflict));
        Assert.True((await scenario.Get("/api/admin/signup")).GetProperty("door").GetProperty("full").GetBoolean());
        var waiting = (await scenario.Get("/api/admin/signup/requests?q=bia")).GetProperty("items")[0].GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = new[] { waiting } });
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", AtDoor("Davi Nunes", "902", plant))).GetProperty("status").GetString());

        // and one address does not fill it alone: so many forms in a minute
        foreach (var ahead in new[] { 0, 1 })
        {
            var (window, minute) = SignupDoor.Forms(new TenantId(SipatOnlineApiFactory.DefaultTenantId), "unknown", DateTime.UtcNow.AddMinutes(ahead));
            await WriteAsync(factory, db => db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO identity."LoginAttemptWindows" ("Key", "WindowStart", "Count") VALUES ({window}, {minute}, {Limits.DoorFormsPerMinute})
                ON CONFLICT ("Key", "WindowStart") DO UPDATE SET "Count" = EXCLUDED."Count"
                """));
        }

        Assert.Equal("signup.busy", await CodeAsync(visitor, AtDoor("Elisa Prado", "903", plant), HttpStatusCode.TooManyRequests));

        async Task<int> DoorOfAsync(string field) => (await scenario.Get("/api/admin/signup")).GetProperty("door").GetProperty(field).GetInt32();
        static (bool, bool) Ways(JsonElement answer) => (answer.GetProperty("available").GetBoolean(), answer.GetProperty("door").GetBoolean());
        static object AtDoor(string name, string? registration, Guid? unitId = null, string? receipt = null, string? picture = null) =>
            new { door = true, receipt = receipt ?? Receipt(), name, registration, unitId, password = Password, pictureBase64 = picture };
    }
}
