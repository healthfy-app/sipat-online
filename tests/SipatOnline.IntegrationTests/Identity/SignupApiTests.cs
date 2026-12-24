using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The signup by a company's link and at its login page, attacked from outside and crowded from inside: whoever has the
/// link and nothing else, whoever only knows the address, whoever is on the HR list, a leaked key, another company's key,
/// the same form sent many times, many people for the last place, a form that lies, and the people who may and may not decide.
/// </summary>
public sealed class SignupApiTests
{
    private const string Password = "galo7verde";
    private static readonly SignupLimitOptions Limits = new();

    [DockerFact]
    public async Task TheLinkAlone_LetsNobodyIn_UntilSomeoneOfTheCompanyDecides()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        await scenario.Send(HttpMethod.Post, $"/api/admin/registry/units/{plant}/sectors", new { names = new[] { "Produção" } });
        var production = (await scenario.Get("/api/admin/registry")).GetProperty("sectors")[0].GetProperty("id").GetGuid();
        await scenario.LaunchAsync(await scenario.TrainingAsync("SIPAT", days: 2));
        using var visitor = Visitor(factory);
        await DoorAsync(scenario, new { isOpen = false });
        Assert.False((await GetAsync(visitor, "/api/signup/available")).GetProperty("available").GetBoolean());

        var link = await LinkAsync(scenario, new { registration = "required", picture = "optional" });
        var key = link.GetProperty("key").GetString()!;
        Assert.Matches("^[0-9A-HJKMNP-TV-Z]{5}(-[0-9A-HJKMNP-TV-Z]{5}){2}$", key);
        Assert.Equal("open", link.GetProperty("state").GetString());

        // the key as someone types it, and what the page gets: nothing beyond the company's name and where one can work
        var opening = await SendAsync(visitor, "/api/signup/open", new { key = key.Replace("-", " ").ToLowerInvariant() });
        Assert.Equal("Integration Test", opening.GetProperty("company").GetString());
        Assert.Equal("Produção", opening.GetProperty("units")[0].GetProperty("sectors")[0].GetProperty("name").GetString());

        var receipt = Receipt();
        var person = Form(key, receipt, "MARIA DAS GRAÇAS DE SOUZA", "12.345-6", unitId: plant, sectorId: production, picture: Jpeg(withPlace: true));
        var sent = await SendAsync(visitor, "/api/signup/register", person);
        Assert.Equal("pending", sent.GetProperty("status").GetString());
        Assert.Equal("123456", sent.GetProperty("login").GetString());
        Assert.Equal("Maria das Graças de Souza", sent.GetProperty("name").GetString());
        Assert.Equal("Produção", sent.GetProperty("sector").GetString());

        // in no list of people (only the administrator is), takes no place, and nobody sees the picture
        Assert.Equal(1, (await scenario.Get("/api/admin/users/participants")).GetProperty("totalCount").GetInt32());
        var waiting = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0];
        var id = waiting.GetProperty("id").GetGuid();
        var picture = waiting.GetProperty("picture").GetString()!;
        Assert.Equal(1, (await scenario.Get("/api/admin/signup/waiting")).GetProperty("waiting").GetInt32());
        // without an HR list there is nothing to check anyone against: no button lets everybody in
        var queued = await scenario.Get("/api/admin/signup/requests");
        Assert.Equal((false, 0), (queued.GetProperty("listed").GetBoolean(), queued.GetProperty("clean").GetInt32()));
        Assert.Empty((await scenario.Get("/api/admin/signup/requests/clean")).GetProperty("ids").EnumerateArray());
        Assert.Equal(1, (await scenario.Get("/api/admin/signup")).GetProperty("people").GetInt32());
        await scenario.PersonAsync("colega");
        using var colleague = await SignInAsync(factory, "colega", "SenhaInicial123");
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(picture)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await colleague.GetAsync(picture)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await colleague.GetAsync($"/api/profile/picture/{id}")).StatusCode);
        using (var shown = await scenario.Admin.GetAsync(picture))
        {
            var bytes = await shown.Content.ReadAsByteArrayAsync();
            Assert.Equal("image/jpeg", shown.Content.Headers.ContentType?.MediaType);
            // where the picture was taken left it on the way in
            Assert.DoesNotContain("GPS", Encoding.Latin1.GetString(bytes));
        }

        // signs in nowhere; the right password is told to wait, a wrong one is told what anyone is told
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("123456", Password)));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("123456", "outra-senha")));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("999999", Password)));
        Assert.Equal("pending", (await SendAsync(visitor, "/api/signup/status", new { receipt })).GetProperty("status").GetString());
        var nobody = await SendAsync(visitor, "/api/signup/status", new { receipt = Receipt() }, HttpStatusCode.NotFound);
        Assert.Equal("signup.receipt.not_found", nobody.GetProperty("code").GetString());
        Assert.Equal("signup.person.waiting", await CodeAsync(visitor, Form(key, Receipt(), "Outra Pessoa", "123456", unitId: plant, sectorId: production), HttpStatusCode.Conflict));

        var approved = await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { id } });
        Assert.Equal(1, approved.GetProperty("done").GetInt32());
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/status", new { receipt })).GetProperty("status").GetString());

        // now a participant like any other, and nothing more: with the trainings, the unit, the sector and the picture
        using var maria = await SignInAsync(factory, "123456", Password);
        Assert.Equal("Collaborator", (await GetAsync(maria, "/api/identity/session")).GetProperty("level").GetString());
        Assert.Equal(2, (await GetAsync(maria, "/api/learning/tracks")).GetArrayLength());
        var profile = await GetAsync(maria, "/api/profile");
        Assert.Equal("Fábrica", profile.GetProperty("unit").GetString());
        Assert.Equal(HttpStatusCode.OK, (await maria.GetAsync(profile.GetProperty("picture").GetString())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scenario.Admin.GetAsync(picture)).StatusCode);
        Assert.Equal("signup.person.exists", await CodeAsync(visitor, Form(key, Receipt(), "Maria Souza", "123456", unitId: plant, sectorId: production), HttpStatusCode.Conflict));

        // the request keeps nothing of the person, and deciding twice changes nothing
        Assert.Equal(0, (await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { id } })).GetProperty("done").GetInt32());
        Assert.Equal(0, (await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = new[] { id } })).GetProperty("done").GetInt32());
        await ReadAsync(factory, async db =>
        {
            var row = await db.SignupRequests.SingleAsync();
            Assert.Equal((string.Empty, null, null, null), (row.Name, row.RegistrationNumber, row.PasswordHash, row.Picture));
            Assert.True(await db.AuditEntries.AnyAsync(entry => entry.Action == "signup.request.approved" && entry.SubjectId == id.ToString("D")));
        });
    }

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
    public async Task ALink_EndsByItsDate_ItsPlaces_ItsCompany_AndAChangeOfKey()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        using var visitor = Visitor(factory);
        await DoorAsync(scenario, new { isOpen = false });
        var link = await LinkAsync(scenario, new { registration = "required", maxPeople = 1 });
        var id = link.GetProperty("id").GetGuid();
        var key = link.GetProperty("key").GetString()!;

        foreach (var wrong in new[] { null, "", "x", "AAAAA-AAAAA-AAAAA", key[..^1], "'; drop table users; --" })
            Assert.Equal("signup.link.unknown", await CodeAsync(visitor, "/api/signup/open", new { key = wrong }, HttpStatusCode.NotFound));
        // a write without the antiforgery token is refused here as everywhere
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsJsonAsync("/api/signup/open", new { key })).StatusCode);

        // the key of this company opens nothing at another's address, nor at the operation's
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        await SendAsync(operation, "/api/platform/companies", new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Bronze"), HttpStatusCode.Created);
        foreach (var host in new[] { "outra-empresa.localhost", "ops.localhost" })
        {
            using var elsewhere = Visitor(factory, host);
            Assert.Equal("signup.link.unknown", await CodeAsync(elsewhere, "/api/signup/open", new { key }, HttpStatusCode.NotFound));
            Assert.Equal("signup.link.unknown", await CodeAsync(elsewhere, Form(key, Receipt(), "Maria Souza", "1"), HttpStatusCode.NotFound));
        }

        // a leaked key is changed: the old one dies at once, even for who already had the form open
        var renewed = await scenario.Send(HttpMethod.Post, $"/api/admin/signup/links/{id}/key", new { });
        Assert.Equal("signup.link.unknown", await CodeAsync(visitor, "/api/signup/open", new { key }, HttpStatusCode.NotFound));
        Assert.Equal("signup.link.unknown", await CodeAsync(visitor, Form(key, Receipt(), "Maria Souza", "1"), HttpStatusCode.NotFound));
        key = renewed.GetProperty("key").GetString()!;

        // the last place: taken by one, gone for the others, given back when that one is refused
        Assert.True((await GetAsync(visitor, "/api/signup/available")).GetProperty("available").GetBoolean());
        var receipt = Receipt();
        await SendAsync(visitor, "/api/signup/register", Form(key, receipt, "Maria Souza", "1"));
        Assert.Equal("signup.link.full", await CodeAsync(visitor, "/api/signup/open", new { key }, HttpStatusCode.Conflict));
        Assert.Equal("signup.link.full", await CodeAsync(visitor, Form(key, Receipt(), "Ana Lima", "2"), HttpStatusCode.Conflict));
        var waiting = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0].GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = new[] { waiting } });
        Assert.Equal("refused", (await SendAsync(visitor, "/api/signup/status", new { receipt })).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfAsync(visitor, "/api/identity/login", new LoginRequest("1", Password)));
        await SendAsync(visitor, "/api/signup/open", new { key });

        // closed, over, and back
        await scenario.Send(HttpMethod.Put, $"/api/admin/signup/links/{id}", Link(new { registration = "required", maxPeople = 5, isOpen = false }));
        Assert.Equal("signup.link.closed", await CodeAsync(visitor, "/api/signup/open", new { key }, HttpStatusCode.Gone));
        Assert.Equal("signup.link.closed", await CodeAsync(visitor, Form(key, Receipt(), "Ana Lima", "2"), HttpStatusCode.Gone));
        Assert.False((await GetAsync(visitor, "/api/signup/available")).GetProperty("available").GetBoolean());
        await scenario.Send(HttpMethod.Put, $"/api/admin/signup/links/{id}", Link(new { registration = "required", maxPeople = 5 }));
        await WriteAsync(factory, db => db.SignupLinks.ExecuteUpdateAsync(set => set.SetProperty(item => item.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1))));
        Assert.Equal("signup.link.expired", await CodeAsync(visitor, "/api/signup/open", new { key }, HttpStatusCode.Gone));
        Assert.Equal("signup.link.expired", await CodeAsync(visitor, Form(key, Receipt(), "Ana Lima", "2"), HttpStatusCode.Gone));

        // a link cannot be made without an end, without places, or for a place the company does not have
        foreach (var bad in new object[]
        {
            new { name = " " }, new { maxPeople = 0 }, new { maxPeople = Limits.PlacesOfLink + 1 }, new { expiresAt = DateTimeOffset.UtcNow.AddMinutes(-5) },
            new { expiresAt = DateTimeOffset.UtcNow.AddDays(400) }, new { unitId = Guid.NewGuid() }, new { registration = "maybe" }
        })
            await scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(bad), HttpStatusCode.BadRequest);

        // what is in the table does not open the door
        await ReadAsync(factory, async db =>
        {
            var stored = await db.SignupLinks.SingleAsync(item => !item.AtLogin);
            var plain = SignupKey.Normalize(key)!;
            Assert.DoesNotContain(plain, stored.KeyHash + stored.KeySealed, StringComparison.OrdinalIgnoreCase);
        });
        using (var removed = await DeleteAsync(scenario.Admin, $"/api/admin/signup/links/{id}")) Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal("signup.link.unknown", await CodeAsync(visitor, "/api/signup/open", new { key }, HttpStatusCode.NotFound));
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

    [DockerFact]
    public async Task AFormThatLies_IsNotBelieved()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        var sectors = new Dictionary<string, Guid>();
        foreach (var (unit, sector) in new[] { (plant, "Produção"), (office, "RH") })
        {
            var registry = await scenario.Send(HttpMethod.Post, $"/api/admin/registry/units/{unit}/sectors", new { names = new[] { sector } });
            sectors[sector] = registry.GetProperty("sectors").EnumerateArray().Single(item => item.GetProperty("name").GetString() == sector).GetProperty("id").GetGuid();
        }

        var key = (await LinkAsync(scenario, new { registration = "optional", email = "required", phone = "optional", picture = "required" })).GetProperty("key").GetString()!;
        using var visitor = Visitor(factory);
        object Good(string? name = "Maria Souza", string? registration = "1", string? email = "maria@empresa.com.br", string? phone = "(31) 98765-4321", Guid? unit = null,
            Guid? sector = null, string? password = Password, string? picture = null, string? receipt = null) => new
            {
                key,
                receipt = receipt ?? Receipt(),
                name,
                registration,
                email,
                phone,
                unitId = unit ?? plant,
                sectorId = sector ?? sectors["Produção"],
                password,
                pictureBase64 = picture ?? Jpeg(),
                // what a hopeful hand would add
                role = "ClientAdmin",
                roles = new[] { "ClientAdmin" },
                tenantId = Guid.NewGuid(),
                isActive = true,
                status = "approved"
            };

        foreach (var (form, code) in new (object, string)[]
        {
            (Good(name: "Maria"), "signup.name.invalid"),
            (Good(name: "Maria <script>alert(1)</script>"), "signup.name.invalid"),
            (Good(name: new string('a', 200) + " Souza"), "signup.name.invalid"),
            (Good(registration: new string('9', 200)), "signup.registration.invalid"),
            (Good(email: null), "signup.email.invalid"),
            (Good(email: "maria"), "signup.email.invalid"),
            (Good(email: new string('a', 300) + "@empresa.com"), "signup.email.invalid"),
            (Good(phone: "123"), "signup.phone.invalid"),
            (Good(unit: Guid.NewGuid()), "signup.unit.invalid"),
            (Good(sector: Guid.NewGuid()), "signup.sector.invalid"),
            (Good(sector: sectors["RH"]), "signup.sector.invalid"),
            (Good(registration: "123456", password: "123456"), "signup.password.invalid"),
            (Good(password: "12345"), "signup.password.invalid"),
            (Good(password: "abc"), "signup.password.invalid"),
            (Good(password: null), "signup.password.invalid"),
            (Good(picture: "isto não é base64"), "signup.picture.invalid"),
            (Good(picture: Convert.ToBase64String("<svg onload=alert(1)>"u8.ToArray())), "signup.picture.invalid"),
            (Good(picture: Convert.ToBase64String(Encoding.UTF8.GetBytes("MZ" + new string('x', 500)))), "signup.picture.invalid"),
            (Good(picture: Jpeg(side: 5000)), "signup.picture.invalid"),
            (Good(receipt: "curto"), "signup.receipt.invalid")
        })
            Assert.Equal(code, await CodeAsync(visitor, form, HttpStatusCode.BadRequest));
        Assert.Equal("signup.picture.invalid", await CodeAsync(visitor, Good(picture: Jpeg(padding: JpegPicture.MaximumBytes)), HttpStatusCode.BadRequest));
        Assert.Equal(0, (await scenario.Get("/api/admin/signup")).GetProperty("links")[0].GetProperty("usedCount").GetInt32());

        // another company's unit is not a unit here
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        var other = await SendAsync(operation, "/api/platform/companies", new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Bronze"), HttpStatusCode.Created);
        using var otherAdmin = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        var foreign = (await SendAsync(otherAdmin, "/api/admin/registry/units", new { names = new[] { "Deles" } })).GetProperty("units")[0].GetProperty("id").GetGuid();
        Assert.Equal("signup.unit.invalid", await CodeAsync(visitor, Good(unit: foreign), HttpStatusCode.BadRequest));
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(new { unitId = foreign }), HttpStatusCode.BadRequest);

        // what was added to the form is worth nothing
        await SendAsync(visitor, "/api/signup/register", Good());
        var id = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0].GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { id }, withoutPicture = true });
        using var maria = await SignInAsync(factory, "1", Password);
        Assert.Equal("Collaborator", (await GetAsync(maria, "/api/identity/session")).GetProperty("level").GetString());
        var profile = await GetAsync(maria, "/api/profile");
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("picture").ValueKind);
        Assert.Equal("31987654321", profile.GetProperty("phone").GetString());

        // a link with its own unit and sector: what the form says about it does not matter
        var fixedKey = (await LinkAsync(scenario, new { registration = "none", unitId = office, sectorId = sectors["RH"] })).GetProperty("key").GetString()!;
        var opening = await SendAsync(visitor, "/api/signup/open", new { key = fixedKey });
        Assert.Equal(("Escritório", "RH"), (opening.GetProperty("unit").GetProperty("name").GetString(), opening.GetProperty("sector").GetProperty("name").GetString()));
        Assert.Equal(1, opening.GetProperty("units").GetArrayLength());
        var placed = await SendAsync(visitor, "/api/signup/register", Form(fixedKey, Receipt(), "João Pereira", "ignorada", unitId: plant, sectorId: sectors["Produção"]));
        Assert.Equal(("Escritório", "RH", "joao.pereira"), (placed.GetProperty("unit").GetString(), placed.GetProperty("sector").GetString(), placed.GetProperty("login").GetString()));
        Assert.NotEqual(Guid.Empty, other.GetProperty("id").GetGuid());
    }

    [DockerFact]
    public async Task OnlyWhoAdministersTheCompany_Decides()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var link = await LinkAsync(scenario, new { registration = "required" });
        var linkId = link.GetProperty("id").GetGuid();
        using var visitor = Visitor(factory);
        await SendAsync(visitor, "/api/signup/register", Form(link.GetProperty("key").GetString()!, Receipt(), "Maria Souza", "1", picture: Jpeg()));
        var waiting = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items")[0];
        var id = waiting.GetProperty("id").GetGuid();
        var picture = waiting.GetProperty("picture").GetString()!;

        await scenario.PersonAsync("colega");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        await SendAsync(operation, "/api/platform/companies", new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), HttpStatusCode.Created);
        using var colleague = await SignInAsync(factory, "colega", "SenhaInicial123");
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");

        (HttpMethod Method, string Path, object Body)[] decisions =
        [
            (HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { id } }),
            (HttpMethod.Post, "/api/admin/signup/requests/refuse", new { ids = new[] { id } }),
            (HttpMethod.Put, $"/api/admin/signup/requests/{id}", new { name = "Nome Trocado", registration = "2" }),
            (HttpMethod.Post, "/api/admin/signup/links", Link(new { })),
            (HttpMethod.Put, $"/api/admin/signup/links/{linkId}", Link(new { })),
            (HttpMethod.Post, $"/api/admin/signup/links/{linkId}/key", new { }),
            (HttpMethod.Put, "/api/admin/signup/door", Door(new { isOpen = false })),
            (HttpMethod.Post, "/api/admin/signup/roster", new { dryRun = false, rows = new[] { new { row = 2, name = "Maria Souza", registration = "1" } } })
        ];
        string[] readings = ["/api/admin/signup", "/api/admin/signup/requests", "/api/admin/signup/requests/clean", "/api/admin/signup/roster", "/api/admin/signup/waiting", picture];
        foreach (var (method, path, body) in decisions)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfAsync(visitor, path, body, method));
            Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(colleague, path, body, method));
            // the operation, outside a company, acts in none
            Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(operation, path, body, method));
        }

        foreach (var path in readings)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await colleague.GetAsync(path)).StatusCode);
        }

        // the administrator of another company finds nothing of this one, and changes nothing of it
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(picture)).StatusCode);
        Assert.Equal(0, (await GetAsync(other, "/api/admin/signup/requests")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await SendAsync(other, "/api/admin/signup/requests/approve", new { ids = new[] { id } })).GetProperty("done").GetInt32());
        Assert.Equal(0, (await SendAsync(other, "/api/admin/signup/requests/refuse", new { ids = new[] { id } })).GetProperty("done").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(other, $"/api/admin/signup/requests/{id}", new { name = "Nome Trocado", registration = "2" }, HttpMethod.Put));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(other, $"/api/admin/signup/links/{linkId}", Link(new { }), HttpMethod.Put));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(other, $"/api/admin/signup/links/{linkId}/key", new { }));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(other, $"/api/admin/signup/links/{linkId}/trust", new { }));
        using (var notTheirs = await DeleteAsync(other, $"/api/admin/signup/links/{linkId}")) Assert.Equal(HttpStatusCode.NotFound, notTheirs.StatusCode);

        // a typing mistake is corrected before letting in, the login follows it, and a number of someone else is not taken
        await scenario.PersonAsync("77");
        Assert.Equal(HttpStatusCode.BadRequest, await StatusOfAsync(scenario.Admin, $"/api/admin/signup/requests/{id}", new { name = "Maria de Souza", registration = "77" }, HttpMethod.Put));
        await scenario.Send(HttpMethod.Put, $"/api/admin/signup/requests/{id}", new { name = "maria de souza", registration = "1-0" }, HttpStatusCode.NoContent);
        var corrected = (await scenario.Get("/api/admin/signup/requests?q=souza")).GetProperty("items")[0];
        Assert.Equal(("Maria de Souza", "10", "10"), (corrected.GetProperty("name").GetString(), corrected.GetProperty("registration").GetString(), corrected.GetProperty("login").GetString()));

        // the operation inside the company decides as the administrator does, and sees the picture from its own address
        Assert.Equal(HttpStatusCode.OK, (await operation.GetAsync(picture)).StatusCode);
        operation.DefaultRequestHeaders.Add("X-Sipat-Company", SipatOnlineApiFactory.DefaultTenantId.ToString("D"));
        Assert.Equal(1, (await GetAsync(operation, "/api/admin/signup/waiting")).GetProperty("waiting").GetInt32());
        operation.DefaultRequestHeaders.Remove("X-Sipat-Company");

        // the number went to someone else meanwhile (the HR sheet): stays waiting, with the reason
        await scenario.PersonAsync("10");
        var late = await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { id } });
        Assert.Equal(0, late.GetProperty("done").GetInt32());
        Assert.Contains("matrícula", late.GetProperty("left")[0].GetProperty("reason").GetString());

        // what nobody decided does not stay for ever
        await WriteAsync(factory, db => db.SignupRequests.ExecuteUpdateAsync(set => set.SetProperty(item => item.CreatedAt, DateTimeOffset.UtcNow.AddDays(-61))));
        await ReadAsync(factory, async db => Assert.Equal(1, await new SignupRetention(db, Options.Create(new SignupOptions())).PurgeAsync(DateTimeOffset.UtcNow, CancellationToken.None)));
    }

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
        Assert.Equal("approved", (await SendAsync(visitor, "/api/signup/status", new { receipt })).GetProperty("status").GetString());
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

    private static Task<JsonElement> LinkAsync(TrainingAudienceScenario scenario, object with) => scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(with));

    /// <summary>A link that can be made, with what each test changes in it.</summary>
    private static Dictionary<string, object?> Link(object with)
    {
        var link = new Dictionary<string, object?>
        {
            ["name"] = "Fábrica, turno da manhã",
            ["unitId"] = null,
            ["sectorId"] = null,
            ["rosterOnly"] = false,
            ["instant"] = false,
            ["maxPeople"] = 50,
            ["expiresAt"] = DateTimeOffset.UtcNow.AddDays(30),
            ["isOpen"] = true,
            ["registration"] = "required",
            ["email"] = "none",
            ["phone"] = "none",
            ["picture"] = "optional"
        };
        foreach (var property in with.GetType().GetProperties()) link[property.Name] = property.GetValue(with);
        return link;
    }

    /// <summary>The operation changes the door of the login page, from inside the company.</summary>
    private static async Task DoorAsync(TrainingAudienceScenario scenario, object with, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var operation = await scenario.OperationAsync();
        using var response = await PostAsync(operation, "/api/admin/signup/door", Door(with), HttpMethod.Put, scenario.TenantId);
        await ParseAsync(response, expected);
    }

    /// <summary>The door of the login page as the company has it, with what each test changes in it.</summary>
    private static Dictionary<string, object?> Door(object with)
    {
        var door = new Dictionary<string, object?>
        {
            ["isOpen"] = true,
            ["rosterOnly"] = false,
            ["askPlace"] = true,
            ["registration"] = "required",
            ["email"] = "none",
            ["phone"] = "none",
            ["picture"] = "optional"
        };
        foreach (var property in with.GetType().GetProperties()) door[property.Name] = property.GetValue(with);
        return door;
    }

    private static object Form(string key, string receipt, string name, string? registration, Guid? unitId = null, Guid? sectorId = null, string? picture = null) =>
        new { key, receipt, name, registration, unitId, sectorId, password = Password, pictureBase64 = picture };

    private static string Receipt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The bytes of a JPEG as the server reads them, with the place it was taken when asked.</summary>
    private static string Jpeg(int side = 512, bool withPlace = false, int padding = 400)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        if (withPlace) { bytes.AddRange([0xFF, 0xE1, 0x00, 0x0B]); bytes.AddRange("Exif GPS\0"u8.ToArray()); }
        bytes.AddRange([0xFF, 0xC0, 0x00, 0x0B, 0x08, (byte)(side >> 8), (byte)side, (byte)(side >> 8), (byte)side, 0x01, 0x01, 0x11, 0x00]);
        bytes.AddRange([0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00]);
        bytes.AddRange(Enumerable.Range(0, padding).Select(index => (byte)(index % 200)));
        bytes.AddRange([0xFF, 0xD9]);
        return Convert.ToBase64String([.. bytes]);
    }

    private static HttpClient Visitor(SipatOnlineApiFactory factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });

    private static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password, string host = "integration-test.localhost")
    {
        var client = Visitor(factory, host);
        await SendAsync(client, host == "ops.localhost" ? "/api/platform/identity/login" : "/api/identity/login", new LoginRequest(login, password), HttpStatusCode.NoContent);
        return client;
    }

    /// <summary>Someone on their own device.</summary>
    private static async Task<HttpStatusCode> RegisterAloneAsync(SipatOnlineApiFactory factory, object form)
    {
        using var device = Visitor(factory);
        return await StatusOfAsync(device, "/api/signup/register", form);
    }

    private static Task<string?> CodeAsync(HttpClient client, object form, HttpStatusCode expected) => CodeAsync(client, "/api/signup/register", form, expected);

    private static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, expected)).GetProperty("code").GetString();

    private static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await PostAsync(client, path, body, HttpMethod.Post);
        return await ParseAsync(response, expected);
    }

    private static async Task<HttpStatusCode> StatusOfAsync(HttpClient client, string path, object body, HttpMethod? method = null)
    {
        using var response = await PostAsync(client, path, body, method ?? HttpMethod.Post);
        return response.StatusCode;
    }

    /// <summary><paramref name="company"/>: the one the operation is in. It goes only with the change, as the page sends it: the token is of the session, and is refused with it.</summary>
    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body, HttpMethod method, Guid? company = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (company is { } inside) request.Headers.Add("X-Sipat-Company", inside.ToString("D"));
        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, string path)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await ParseAsync(response, HttpStatusCode.OK);
    }

    private static async Task<JsonElement> ParseAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task ReadAsync(SipatOnlineApiFactory factory, Func<PlatformDbContext, Task> read)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await read(scope.ServiceProvider.GetRequiredService<PlatformDbContext>());
    }

    private static Task WriteAsync(SipatOnlineApiFactory factory, Func<PlatformDbContext, Task> write) => ReadAsync(factory, write);
}
