using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>Someone asks on the site to be a partner, and the operation refuses it once and approves it next, through the API and the database.</summary>
public sealed class PartnerApplicationApiTests
{
    private const string Email = "ana@revenda.test";
    private const string Password = "senha-da-ana";

    [DockerFact]
    public async Task A_refused_request_is_out_of_the_way_of_the_next_and_who_is_approved_is_told()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var site = scenario.ClientAt("localhost");

        var refused = await ApplyAsync(site);
        using (var list = JsonDocument.Parse(await PartnerScenario.TextAsync(scenario.Operator, "/api/platform/partners")))
        {
            var waiting = list.RootElement.EnumerateArray().Single(partner => partner.GetProperty("id").GetGuid() == refused);
            Assert.Equal((true, "Ana Prado", Email), (waiting.GetProperty("awaitingApproval").GetBoolean(), waiting.GetProperty("managerName").GetString(),
                waiting.GetProperty("managerLogin").GetString()));
        }

        await DecideAsync(scenario, refused, approve: false);

        // the same address and the same e-mail: nothing of the first request is in the way
        var asked = await ApplyAsync(site);
        Assert.NotEqual(refused, asked);
        await DecideAsync(scenario, asked, approve: true);

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetServices<ISiteMailWriter>().Single(item => item.Kind == SiteMailKind.PartnerApproved);
        Assert.Equal(Email, (await writer.WriteAsync(asked, CancellationToken.None))?.To);
        Assert.Null(await writer.WriteAsync(refused, CancellationToken.None));

        using var manager = scenario.ClientAt("revenda-sul.localhost");
        Assert.Equal(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/identity/login",
            new { loginIdentifier = Email, password = Password }));
    }

    private static async Task<Guid> ApplyAsync(HttpClient site)
    {
        using var response = await site.PostAsJsonAsync("/api/site/partner-requests", new
        {
            key = "revenda-sul",
            name = "Revenda Sul",
            cnpj = "11.222.333/0001-81",
            managerName = "Ana Prado",
            email = Email,
            phone = "(11) 98888-7777",
            password = Password,
        });
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, text);
        using var answer = JsonDocument.Parse(text);
        return answer.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task DecideAsync(PartnerScenario scenario, Guid partner, bool approve) =>
        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Post, $"/api/platform/partners/{partner}/approval", new { approve }));
}
