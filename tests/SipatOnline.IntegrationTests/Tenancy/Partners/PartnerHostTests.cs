using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>The partner's own address: its brand and its managers' sign-in, and none of a company's doors.</summary>
public sealed class PartnerHostTests
{
    [DockerFact]
    public async Task The_partner_address_answers_its_brand()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var anonymous = scenario.ClientAt("parceiro-a.localhost");

        using var brand = JsonDocument.Parse(await PartnerScenario.TextAsync(anonymous, "/api/tenant/branding"));
        Assert.True(brand.RootElement.GetProperty("partnerPortal").GetBoolean());
        Assert.False(brand.RootElement.GetProperty("platformPortal").GetBoolean());
        Assert.Equal($"{PartnerScenario.PartnerMark} Alfa", brand.RootElement.GetProperty("tenantName").GetString());
    }

    [DockerFact]
    public async Task The_partner_address_has_no_company_doors()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        foreach (var path in new[] { "/api/admin/learning/certificates", "/api/learning/ranking", "/api/chat/state", "/api/signup/available", "/api/admin/users/participants" })
            Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get, path));
    }

    [DockerFact]
    public async Task A_manager_does_not_sign_in_at_a_company_address()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        using var atCompany = scenario.ClientAt("empresa-a.localhost");

        Assert.NotEqual(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(atCompany, HttpMethod.Post, "/api/identity/login",
            new { loginIdentifier = "gestor-a", password = PartnerScenario.ManagerPassword }));
    }

    [DockerFact]
    public async Task The_session_of_a_manager_resells()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        using var session = JsonDocument.Parse(await PartnerScenario.TextAsync(manager, "/api/identity/session"));
        var can = session.RootElement.GetProperty("can");
        Assert.True(can.GetProperty("resell").GetBoolean());
        Assert.False(can.GetProperty("learn").GetBoolean());
        Assert.False(can.GetProperty("manage").GetBoolean());
        Assert.False(can.GetProperty("operate").GetBoolean());
    }

    [DockerFact]
    public async Task An_inactive_partner_address_is_gone()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            (await db.Tenants.FindAsync(scenario.PartnerA))!.IsActive = false;
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<SipatOnline.Tenancy.Infrastructure.TenantHostCache>().Forget("parceiro-a");
        }

        using var session = await manager.GetAsync("/api/identity/session");
        Assert.Equal(HttpStatusCode.NotFound, session.StatusCode);
    }
}
