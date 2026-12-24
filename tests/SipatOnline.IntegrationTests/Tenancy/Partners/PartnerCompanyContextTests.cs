using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>The manager of a partner goes inside its companies by the operation's own way, and nowhere else.</summary>
public sealed class PartnerCompanyContextTests
{
    [DockerFact]
    public async Task A_manager_enters_only_companies_of_their_partner()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        foreach (var company in new[] { scenario.CompanyOfB.TenantId, scenario.Direct.TenantId, Guid.NewGuid(), scenario.PartnerB })
            Assert.Equal(HttpStatusCode.NotFound,
                await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/learning/certificates", company: company));
    }

    [DockerFact]
    public async Task An_unlinked_company_closes_at_once()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            (await db.Tenants.FindAsync(scenario.CompanyOfA.TenantId))!.PartnerId = null;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound,
            await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/learning/certificates", company: scenario.CompanyOfA.TenantId));
    }

    [DockerFact]
    public async Task The_operation_header_still_answers_403_outside_its_address()
    {
        await using var scenario = await PartnerScenario.StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, await PartnerScenario.StatusOf(scenario.CompanyOfA.Admin, HttpMethod.Get,
            "/api/admin/learning/certificates", company: scenario.CompanyOfB.TenantId));
    }

    [DockerFact]
    public async Task Entering_is_written_once()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var company = scenario.CompanyOfA.TenantId;

        await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/learning/certificates", company: company);
        await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/learning/certificates", company: company);
        await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Get, "/api/admin/learning/certificates", company: company);

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var lines = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().AuditEntries.IgnoreQueryFilters()
            .Where(line => line.Action == "tenant.entered" && line.TenantId == company).Select(line => line.SubjectType).ToListAsync();
        Assert.Equal(1, lines.Count(subject => subject.StartsWith("partner:", StringComparison.Ordinal)));
        Assert.Equal(1, lines.Count(subject => subject == "operation"));
    }

    [DockerFact]
    public async Task A_manager_opens_the_site_checkout_of_their_company_and_of_no_other()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        var (status, text) = await PartnerScenario.AnswerOf(manager, HttpMethod.Post, "/api/admin/renewals", new { }, company: scenario.CompanyOfA.TenantId);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("/contratar#renovar=", text, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound,
            await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/renewals", new { }, company: scenario.CompanyOfB.TenantId));
    }
}
