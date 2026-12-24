using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Whoever has the link and nothing else gets nobody in, a link ends by its date, places, company and key, and a form
/// that lies is not believed.
/// </summary>
public sealed class SignupByLinkTests : SignupScene
{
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
}
