using System.Net;
using System.Text.Json;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>The partner's panel: its managers see their companies, the operation sees the same and only reads.</summary>
public sealed class PartnerPanelApiTests
{
    [DockerFact]
    public async Task A_manager_sees_only_their_companies()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        using var panel = JsonDocument.Parse(await PartnerScenario.TextAsync(manager, "/api/partner/panel"));
        var ids = panel.RootElement.GetProperty("cards").EnumerateArray().Select(card => card.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal([scenario.CompanyOfA.TenantId], ids);
        Assert.Equal(1, panel.RootElement.GetProperty("companies").GetInt32());
    }

    [DockerFact]
    public async Task The_operation_sees_as_the_partner()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var own = await PartnerScenario.TextAsync(manager, "/api/partner/panel");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/partner/panel");
        request.Headers.Add("X-Sipat-Partner", scenario.PartnerA.ToString("D"));
        using var response = await scenario.Operator.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(own, await response.Content.ReadAsStringAsync());
    }

    [DockerFact]
    public async Task Seeing_as_the_partner_never_writes()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put, "/api/partner/identity",
            new { primaryColor = "#112233", secondaryColor = "#445566" }, partner: scenario.PartnerA));
        Assert.Equal(HttpStatusCode.Forbidden, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Get, "/api/platform/companies",
            partner: scenario.PartnerA));
    }

    [DockerFact]
    public async Task A_manager_changes_the_partner_brand()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        var (status, text) = await PartnerScenario.AnswerOf(manager, HttpMethod.Put, "/api/partner/identity",
            new { primaryColor = "#112233", secondaryColor = "#445566" });
        Assert.Equal(HttpStatusCode.OK, status);
        // what comes back is still the partner's address: the page keeps its panel instead of going round in circles
        using (var saved = JsonDocument.Parse(text)) Assert.True(saved.RootElement.GetProperty("partnerPortal").GetBoolean());
        using var brand = JsonDocument.Parse(await PartnerScenario.TextAsync(manager, "/api/tenant/branding"));
        Assert.Equal("#112233", brand.RootElement.GetProperty("primaryColor").GetString(), ignoreCase: true);
    }

    [DockerFact]
    public async Task A_company_admin_never_reaches_the_panel()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.NotEqual(HttpStatusCode.OK, await PartnerScenario.StatusOf(scenario.CompanyOfA.Admin, HttpMethod.Get, "/api/partner/panel"));
    }
}
