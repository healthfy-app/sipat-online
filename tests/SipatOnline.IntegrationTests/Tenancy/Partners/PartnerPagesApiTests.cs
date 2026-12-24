using System.Net;
using System.Text.Json;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>
/// The pages of many companies the operation has (likes, comments, chat), read by a partner at its address: the same
/// routes' handlers, kept to the partner's companies, and nothing of another partner's even when it is asked for.
/// </summary>
public sealed class PartnerPagesApiTests
{
    private static string[] Ids(string json, string property = "id")
    {
        using var document = JsonDocument.Parse(json);
        return [.. document.RootElement.EnumerateArray().Select(item => item.GetProperty(property).GetString()!)];
    }

    [DockerFact]
    public async Task The_comments_and_the_chat_are_of_the_partners_companies_only()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var own = scenario.CompanyOfA.TenantId.ToString("D");

        Assert.Equal([own], Ids(await PartnerScenario.TextAsync(manager, "/api/partner/comments")));
        Assert.Equal([own], Ids(await PartnerScenario.TextAsync(manager, "/api/partner/chat/companies")));
    }

    [DockerFact]
    public async Task The_likes_of_another_partners_company_are_never_read()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        var (status, text) = await PartnerScenario.AnswerOf(manager, HttpMethod.Get, $"/api/partner/video-likes?companyId={scenario.CompanyOfB.TenantId:D}");
        Assert.Equal(HttpStatusCode.OK, status);
        using var report = JsonDocument.Parse(text);
        Assert.Equal(0, report.RootElement.GetProperty("likes").GetInt32());
        Assert.Empty(report.RootElement.GetProperty("companies").EnumerateArray());
    }

    [DockerFact]
    public async Task The_operation_sees_the_same_pages_as_the_partner()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/partner/comments");
        request.Headers.Add("X-Sipat-Partner", scenario.PartnerA.ToString("D"));
        using var response = await scenario.Operator.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([scenario.CompanyOfA.TenantId.ToString("D")], Ids(await response.Content.ReadAsStringAsync()));
    }

    [DockerFact]
    public async Task A_company_admin_never_reads_the_partner_pages()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.NotEqual(HttpStatusCode.OK, await PartnerScenario.StatusOf(scenario.CompanyOfA.Admin, HttpMethod.Get, "/api/partner/comments"));
        Assert.NotEqual(HttpStatusCode.OK, await PartnerScenario.StatusOf(scenario.CompanyOfA.Admin, HttpMethod.Get, "/api/partner/chat/companies"));
    }
}
