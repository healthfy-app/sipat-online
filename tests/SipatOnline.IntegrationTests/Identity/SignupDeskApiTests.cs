using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Who may and who may not decide on the requests to enter a company.
/// </summary>
public sealed class SignupDeskApiTests : SignupScene
{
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
}
