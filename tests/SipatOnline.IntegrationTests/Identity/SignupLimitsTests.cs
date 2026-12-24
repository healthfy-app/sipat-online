using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The HR list lets each of its people in once, guessing gets nobody in, and many people at once never pass the places
/// of a link.
/// </summary>
public sealed class SignupLimitsTests : SignupScene
{
    [DockerFact]
    public async Task TheHrList_LetsEachOfItsPeopleInOnce_AndNobodyElse()
    {
        var clock = new StoppableClock();
        await using var scenario = await TrainingAudienceScenario.StartAsync(clock);
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        var production = await scenario.SectorAsync("Produção");
        await scenario.LaunchAsync(await scenario.TrainingAsync("SIPAT", days: 1));
        var rows = new object[]
        {
            new { row = 2, name = "MARIA DAS GRAÇAS DE SOUZA", registration = "12.345-6", unit = "fabrica", sector = "PRODUCAO" },
            new { row = 3, name = "João Pereira", registration = "777", unit = "", sector = (string?)null },
            new { row = 4, name = "Sem Matrícula", registration = "" },
            new { row = 5, name = "Carlos", registration = "888" },
            new { row = 6, name = "Ana Lima", registration = "999", unit = "Filial que não existe" },
            new { row = 7, name = "Repetida Silva", registration = "777" }
        };
        // the preview saves nothing
        var preview = await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = true, rows });
        Assert.Equal(0, (await scenario.Get("/api/admin/signup/roster")).GetProperty("total").GetInt32());
        var added = await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows });
        Assert.Equal(preview.ToString(), added.ToString());
        Assert.Equal(2, added.GetProperty("added").GetInt32());
        Assert.Equal([4, 5, 6, 7], added.GetProperty("refused").EnumerateArray().Select(item => item.GetProperty("row").GetInt32()));
        Assert.Equal(2, (await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows = rows[..2] })).GetProperty("unchanged").GetInt32());

        // the list alone lets nobody in: unless the company turned that on, who is on it waits for a person like anyone
        var careful = (await LinkAsync(scenario, new { registration = "required" })).GetProperty("key").GetString()!;
        using var visitor = Visitor(factory);
        var listed = await SendAsync(visitor, "/api/signup/register", Form(careful, Receipt(), "Joao Pereira", "777", unitId: plant));
        Assert.Equal("pending", listed.GetProperty("status").GetString());
        var first = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0];
        Assert.Empty(first.GetProperty("alerts").EnumerateArray());
        Assert.Equal(1, (await scenario.Get("/api/admin/signup/requests")).GetProperty("clean").GetInt32());
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = new[] { first.GetProperty("id").GetGuid() } });

        var key = (await LinkAsync(scenario, new { registration = "required", instant = true })).GetProperty("key").GetString()!;
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(new { registration = "optional", instant = true }), HttpStatusCode.BadRequest);

        // on the list: in at once, with the name, the unit and the sector the HR has, whatever was chosen on the form
        var entered = await SendAsync(visitor, "/api/signup/register", Form(key, Receipt(), "maria souza", "12.3456", unitId: office));
        Assert.Equal("approved", entered.GetProperty("status").GetString());
        Assert.Equal("Maria das Graças de Souza", entered.GetProperty("name").GetString());
        Assert.Equal("Fábrica", entered.GetProperty("unit").GetString());
        Assert.Equal("Produção", entered.GetProperty("sector").GetString());
        using var maria = await SignInAsync(factory, "123456", Password);
        Assert.Equal(1, (await GetAsync(maria, "/api/learning/tracks")).GetArrayLength());

        // someone placed there made the sector one of that unit: from now on the form asks for it
        Assert.Equal("signup.sector.invalid", await CodeAsync(visitor, Form(key, Receipt(), "Roberto Estranho", "777", unitId: plant), HttpStatusCode.BadRequest));
        object Worker(string with, string name, string registration) => Form(with, Receipt(), name, registration, unitId: plant, sectorId: production);

        // each line once
        Assert.Equal("signup.person.exists", await CodeAsync(visitor, Worker(key, "Maria Souza", "123456"), HttpStatusCode.Conflict));
        // someone else's number, or a number nobody has: waits for a person to look, with the reason
        await SendAsync(visitor, "/api/signup/register", Worker(key, "Roberto Estranho", "777"));
        await SendAsync(visitor, "/api/signup/register", Worker(key, "Fulano Desconhecido", "555"));
        var queue = await scenario.Get("/api/admin/signup/requests");
        Assert.Equal(2, queue.GetProperty("total").GetInt32());
        Assert.Equal(0, queue.GetProperty("clean").GetInt32());
        var stranger = queue.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("registration").GetString() == "777");
        Assert.Equal(["other_name"], stranger.GetProperty("alerts").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal("João Pereira", stranger.GetProperty("listName").GetString());
        Assert.Equal(["off_list"], queue.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("registration").GetString() == "555")
            .GetProperty("alerts").EnumerateArray().Select(item => item.GetString()));
        Assert.Empty((await scenario.Get("/api/admin/signup/requests/clean")).GetProperty("ids").EnumerateArray());

        // someone else waiting with the number does not hold the one whose number it is, nor is let in afterwards
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/register", Worker(key, "Joao Pereira", "777"))).GetProperty("status").GetString());
        var strangers = new { ids = new[] { stranger.GetProperty("id").GetGuid() } };
        Assert.Equal(["claimed"], (await scenario.Get("/api/admin/signup/requests?q=777")).GetProperty("items")[0].GetProperty("alerts").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(0, (await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", strangers)).GetProperty("done").GetInt32());
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", strangers);

        // a link only for who is on the list keeps nothing of the others, and does not go on answering who keeps trying
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows = new[] { new { row = 2, name = "Ana Lima", registration = "999" } } });
        var strict = (await LinkAsync(scenario, new { registration = "required", rosterOnly = true, instant = true })).GetProperty("key").GetString()!;
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(new { registration = "optional", rosterOnly = true }), HttpStatusCode.BadRequest);
        Assert.Equal("signup.roster.unknown", await CodeAsync(visitor, Worker(strict, "Outra Pessoa", "999"), HttpStatusCode.Forbidden));
        Assert.Equal("signup.roster.unknown", await CodeAsync(visitor, Worker(strict, "Ana Lima", "1000"), HttpStatusCode.Forbidden));
        Assert.Equal(1, (await scenario.Get("/api/admin/signup/requests")).GetProperty("total").GetInt32());
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/register", Worker(strict, "Ana Lima", "999"))).GetProperty("status").GetString());
        // counted per minute: with the clock stopped, every attempt falls in the same one
        clock.Stop();
        var answers = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < Limits.RefusalsPerMinute + 5; attempt++)
            answers.Add(await StatusOfAsync(visitor, "/api/signup/register", Worker(strict, "Outra Pessoa", $"4{attempt:000}")));
        Assert.Contains(HttpStatusCode.TooManyRequests, answers);

        var roster = await scenario.Get("/api/admin/signup/roster");
        Assert.Equal((3, 3), (roster.GetProperty("total").GetInt32(), roster.GetProperty("claimed").GetInt32()));
        // emptying the list takes nobody's access away
        using (var cleared = await DeleteAsync(scenario.Admin, "/api/admin/signup/roster")) Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await maria.GetAsync("/api/identity/session")).StatusCode);
    }

    [DockerFact]
    public async Task GuessingOneByOne_GetsNobodyIn_EvenWhenItGuessesRight()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        using var visitor = Visitor(factory);
        var rows = new[] { "Maria Souza", "João Lima", "Ana Dias", "Bia Ramos" }.Select((name, index) => new { row = index + 2, name, registration = $"{123 + index}" }).ToArray();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows });
        var link = await LinkAsync(scenario, new { registration = "required", rosterOnly = true, instant = true, maxPeople = 20 });
        var (id, key) = (link.GetProperty("id").GetGuid(), link.GetProperty("key").GetString()!);
        object Guess(string name, string registration) => Form(key, Receipt(), name, registration);
        async Task<JsonElement> DeskAsync() => (await scenario.Get("/api/admin/signup")).GetProperty("links")[0];

        // who really works there gets it wrong now and then
        Assert.Equal("signup.roster.unknown", await CodeAsync(visitor, Guess("João Lima", "999"), HttpStatusCode.Forbidden));
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/register", Guess("João Lima", "124"))).GetProperty("status").GetString());
        Assert.False((await DeskAsync()).GetProperty("guarded").GetBoolean());

        // a name everybody knows, with one number after the other, from address after address
        for (var number = 0; number < SignupGuard.MissLimit(20) - 1; number++)
        {
            if (number % 15 == 0) await WriteAsync(factory, db => db.LoginAttemptWindows.ExecuteDeleteAsync());
            Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(visitor, "/api/signup/register", Guess("Maria Souza", $"8{number:000}")));
        }

        // the right one, at last: it waits for a person, like anyone
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", Guess("Maria Souza", "123"))).GetProperty("status").GetString());
        Assert.Equal((true, 40), ((await DeskAsync()).GetProperty("guarded").GetBoolean(), (await DeskAsync()).GetProperty("misses").GetInt32()));
        Assert.Equal(2, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());
        // it is on the list as it said, so the company decides about it with the others it can check
        Assert.Equal(1, (await scenario.Get("/api/admin/signup/requests")).GetProperty("clean").GetInt32());

        // someone of the company looked and it is their own people: the list lets in again
        Assert.False((await scenario.Send(HttpMethod.Post, $"/api/admin/signup/links/{id}/trust", new { })).GetProperty("guarded").GetBoolean());
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/register", Guess("Ana Dias", "125"))).GetProperty("status").GetString());
        // a link that leaked starts again with the new key, and the guesses of the old one do not follow it
        await WriteAsync(factory, db => db.SignupLinks.ExecuteUpdateAsync(set => set.SetProperty(item => item.Misses, 500)));
        Assert.False((await scenario.Send(HttpMethod.Post, $"/api/admin/signup/links/{id}/key", new { })).GetProperty("guarded").GetBoolean());

        // and an address that was refused too many times in a minute is not answered, not even when it gets one right
        key = (await DeskAsync()).GetProperty("key").GetString()!;
        foreach (var ahead in new[] { 0, 1 })
        {
            var (window, minute) = SignupRefusalCounter.Refusals(new TenantId(SipatOnlineApiFactory.DefaultTenantId), "unknown", DateTime.UtcNow.AddMinutes(ahead));
            await WriteAsync(factory, db => db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO identity."LoginAttemptWindows" ("Key", "WindowStart", "Count") VALUES ({window}, {minute}, {Limits.RefusalsPerMinute})
                ON CONFLICT ("Key", "WindowStart") DO UPDATE SET "Count" = EXCLUDED."Count"
                """));
        }

        Assert.Equal("signup.too_many", await CodeAsync(visitor, Guess("Bia Ramos", "126"), HttpStatusCode.TooManyRequests));
        Assert.Equal(3, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());
    }

    [DockerFact]
    public async Task ManyPeopleAtOnce_NeverPassThePlaces_NorBecomeTwo()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;

        // forty people for ten places, at the same moment
        var crowded = (await LinkAsync(scenario, new { registration = "required", maxPeople = 10 })).GetProperty("key").GetString()!;
        var crowd = await Task.WhenAll(Enumerable.Range(0, 40).Select(index => RegisterAloneAsync(factory, Form(crowded, Receipt(), "Maria Souza", $"A{index:000}"))));
        Assert.Equal(10, crowd.Count(status => status == HttpStatusCode.OK));
        Assert.Equal(30, crowd.Count(status => status == HttpStatusCode.Conflict));

        // the same form sent by a nervous thumb on a bad connection is one person, and one place
        var calm = (await LinkAsync(scenario, new { registration = "none", maxPeople = 100 })).GetProperty("key").GetString()!;
        var same = Form(calm, Receipt(), "José Nervoso", null);
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => RegisterAloneAsync(factory, same))), status => Assert.Equal(HttpStatusCode.OK, status));

        // twenty people with one name and no registration: a login for each
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => RegisterAloneAsync(factory, Form(calm, Receipt(), "Ana Lima", null)))), status => Assert.Equal(HttpStatusCode.OK, status));

        // and the same name by two links at once, where nothing makes one wait for the other
        var twin = (await LinkAsync(scenario, new { registration = "none", maxPeople = 99 })).GetProperty("key").GetString()!;
        var duel = await Task.WhenAll(Enumerable.Range(0, 6).Select(index => RegisterAloneAsync(factory, Form(index % 2 == 0 ? calm : twin, Receipt(), "Ana Lima", null))));
        Assert.All(duel, status => Assert.Equal(HttpStatusCode.OK, status));
        await ReadAsync(factory, async db =>
        {
            Assert.Equal(1, await db.SignupRequests.CountAsync(item => item.Name == "José Nervoso"));
            var logins = await db.SignupRequests.Where(item => item.Name == "Ana Lima").Select(item => item.Login).ToListAsync();
            Assert.Equal(26, logins.Distinct().Count());
            Assert.Contains("ana.lima", logins);
            var links = await db.SignupLinks.OrderBy(item => item.MaxPeople).Select(item => item.UsedCount).ToListAsync();
            Assert.Equal([10, 3, 24], links);
        });

        // many people with one registration: one of them
        var numbered = (await LinkAsync(scenario, new { registration = "required", instant = true, maxPeople = 100 })).GetProperty("key").GetString()!;
        var claim = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => RegisterAloneAsync(factory, Form(numbered, Receipt(), "Carla Dias", "777"))));
        Assert.Equal(1, claim.Count(status => status == HttpStatusCode.OK));

        // what the company bought holds when letting people in, also with two administrators pressing at once; the
        // administrator takes one of the places
        var tenant = SipatOnlineApiFactory.DefaultTenantId;
        await WriteAsync(factory, db => db.Tenants.Where(item => item.Id == tenant).ExecuteUpdateAsync(set => set.SetProperty(item => item.MaxPeople, 6)));
        var ids = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = ids[..6] }, HttpStatusCode.Conflict);
        using var second = await SignInAsync(factory, "admin-root", "AdminPassword123");
        var both = await Task.WhenAll(
            StatusOfAsync(scenario.Admin, "/api/admin/signup/requests/approve", new { ids = ids[..3] }),
            StatusOfAsync(second, "/api/admin/signup/requests/approve", new { ids = ids[..3] }));
        Assert.All(both, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(4, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());

        // full: who is on the list waits too, instead of being turned away or passing the limit
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = ids[3..5] });
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows = new[] { new { row = 2, name = "Bia Ramos", registration = "4242" } } });
        using var visitor = Visitor(factory);
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/register", Form(numbered, Receipt(), "Bia Ramos", "4242"))).GetProperty("status").GetString());
        Assert.Equal(6, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());
        // and once there is room, it is let in with no alert, and its line is used
        await WriteAsync(factory, db => db.Tenants.Where(item => item.Id == tenant).ExecuteUpdateAsync(set => set.SetProperty(item => item.MaxPeople, 7)));
        var clean = (await scenario.Get("/api/admin/signup/requests/clean")).GetProperty("ids").EnumerateArray().Select(item => item.GetGuid()).ToArray();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = clean });
        Assert.Equal(1, (await scenario.Get("/api/admin/signup/roster")).GetProperty("claimed").GetInt32());
    }
}
