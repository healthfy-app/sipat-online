using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>A unit the company takes off its list while only the signup has it: the HR list, a link and who waits to be let in.</summary>
public sealed class SignupPlacesTests : SignupScene
{
    [DockerFact]
    public async Task AUnitOnlyTheSignupHas_IsPutAwayAndNotDeleted_AndNobodyNewGoesToIt()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (listed, linked) = (await scenario.UnitAsync("Obra da lista"), await scenario.UnitAsync("Obra do link"));
        var (asked, open) = (await scenario.UnitAsync("Obra de quem espera"), await scenario.UnitAsync("Fábrica"));
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/roster",
            new { dryRun = false, rows = new[] { new { row = 2, name = "Maria das Graças Souza", registration = "123", unit = "Obra da lista" } } });
        var ofTheUnit = (await LinkAsync(scenario, new { unitId = linked })).GetProperty("key").GetString()!;
        var ofTheCompany = (await LinkAsync(scenario, new { })).GetProperty("key").GetString()!;
        using var visitor = Visitor(scenario.Factory);
        await SendAsync(visitor, "/api/signup/register", Form(ofTheCompany, Receipt(), "João Pereira", "777", unitId: asked));

        foreach (var unit in new[] { listed, linked, asked })
            Assert.False((await scenario.Send(HttpMethod.Delete, $"/api/admin/registry/units/{unit}", new { })).GetProperty("deleted").GetBoolean());

        // by the link of a unit put away the person says theirs, and the list no longer sends anyone to its own
        await SendAsync(visitor, "/api/signup/register", Form(ofTheUnit, Receipt(), "Maria Souza", "123", unitId: open));
        var maria = (await scenario.Get("/api/admin/signup/requests")).GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "Maria Souza").GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, "/api/admin/signup/requests/approve", new { ids = new[] { maria } });

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.Equal(open, (await db.Users.SingleAsync(user => user.RegistrationNumber == "123")).UnitId);
        // each keeps what it had, so bringing the unit back is enough
        Assert.Equal(listed, (await db.SignupRoster.SingleAsync()).UnitId);
        Assert.Equal(1, await db.SignupLinks.CountAsync(link => link.UnitId == linked));
        Assert.Equal(1, await db.SignupRequests.CountAsync(request => request.UnitId == asked));
    }
}
