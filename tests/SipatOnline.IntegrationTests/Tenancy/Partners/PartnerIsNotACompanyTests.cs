using System.Net;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>A partner is not a client: no list, number or choice of companies of the operation has it.</summary>
public sealed class PartnerIsNotACompanyTests
{
    private static readonly string[] Lists =
    [
        "/api/platform/dashboard",
        "/api/platform/companies",
        "/api/platform/chat/companies",
        "/api/platform/comments",
        "/api/platform/video-likes",
        "/api/platform/playback-quality",
        "/api/platform/finance",
        "/api/platform/sipat-calendar",
    ];

    [DockerFact]
    public async Task A_partner_is_never_listed_as_a_company()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        foreach (var path in Lists)
        {
            var text = await PartnerScenario.TextAsync(scenario.Operator, path);
            Assert.False(text.Contains("\"parceiro-a\"", StringComparison.Ordinal) || text.Contains("\"parceiro-b\"", StringComparison.Ordinal),
                $"{path} lists a partner: {text}");
            // the dashboard names the partner of a company (partnerName); nowhere else is a partner's name
            if (path != "/api/platform/dashboard")
                Assert.False(text.Contains(PartnerScenario.PartnerMark, StringComparison.Ordinal), $"{path} lists a partner: {text}");
        }

        Assert.Contains("Empresa do A", await PartnerScenario.TextAsync(scenario.Operator, "/api/platform/dashboard"));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Get, $"/api/platform/companies/{scenario.PartnerA:D}", null));
    }

    [DockerFact]
    public async Task A_video_is_not_given_to_a_partner()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.BadRequest, await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put,
            "/api/platform/catalog/videos/companies",
            new { videoIds = Array.Empty<Guid>(), add = new[] { scenario.PartnerA }, remove = Array.Empty<Guid>() }));
    }
}
