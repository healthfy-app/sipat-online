using System.Net;
using System.Text.Json;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>The operation opens partners, gives them managers and puts companies under them.</summary>
public sealed class PartnerOperationApiTests
{
    [DockerFact]
    public async Task The_operation_creates_a_partner_with_its_first_manager()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.Created, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Post, "/api/platform/partners",
            new { key = "parceiro-novo", name = "Parceiro Novo", cnpj = "11.222.333/0001-81", manager = new { login = "gestor-novo", name = "Gestor Novo", password = "GestorNovo123" } }));

        using var manager = scenario.ClientAt("parceiro-novo.localhost");
        Assert.Equal(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/identity/login",
            new { loginIdentifier = "gestor-novo", password = "GestorNovo123" }));
        using var session = JsonDocument.Parse(await PartnerScenario.TextAsync(manager, "/api/identity/session"));
        Assert.True(session.RootElement.GetProperty("can").GetProperty("resell").GetBoolean());
        Assert.Contains("Parceiro Novo", await PartnerScenario.TextAsync(scenario.Operator, "/api/platform/partners"));
    }

    [DockerFact]
    public async Task A_partner_key_cannot_take_a_company_key()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        foreach (var key in new[] { "empresa-a", "ops" })
            Assert.True(HttpStatusCode.Created != await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Post, "/api/platform/partners",
                new { key, name = "Outro", cnpj = "11.222.333/0001-81", manager = new { login = "g", name = "G", password = "GestorNovo123" } }));
    }

    [DockerFact]
    public async Task A_company_linked_to_a_partner_shows_it_on_the_dashboard()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put,
            $"/api/platform/companies/{scenario.CompanyOfB.TenantId}/partner", new { partnerId = scenario.PartnerA }));
        Assert.Contains($"{PartnerScenario.PartnerMark} Alfa", await PartnerScenario.TextAsync(scenario.Operator, "/api/platform/dashboard"));
        Assert.Equal(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Delete,
            $"/api/platform/companies/{scenario.CompanyOfB.TenantId}/partner"));
    }

    [DockerFact]
    public async Task Linking_to_a_company_is_refused()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.BadRequest, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put,
            $"/api/platform/companies/{scenario.CompanyOfA.TenantId}/partner", new { partnerId = scenario.CompanyOfB.TenantId }));
    }
}
