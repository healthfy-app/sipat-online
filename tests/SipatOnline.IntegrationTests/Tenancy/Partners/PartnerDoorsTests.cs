using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware.Partners;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>What the manager of a partner does inside one of its companies, and what stays closed to them.</summary>
public sealed class PartnerDoorsTests
{
    [DockerFact]
    public async Task Every_door_of_the_list_exists()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        var doors = scenario.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => PartnerAllowList.KeyOf(method, endpoint.RoutePattern.RawText)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain(PartnerAllowList.Doors, door => !doors.Contains(door));
        Assert.DoesNotContain(PartnerAllowList.AdministratorTargets, door => !PartnerAllowList.Doors.Contains(door));
        Assert.DoesNotContain(PartnerAllowList.Doors, door => door.Contains("/help/support", StringComparison.OrdinalIgnoreCase) ||
            (door.Contains("/help", StringComparison.OrdinalIgnoreCase) && door.EndsWith("/messages", StringComparison.OrdinalIgnoreCase)) ||
            door.Contains("/api/platform", StringComparison.OrdinalIgnoreCase));
    }

    [DockerFact]
    public async Task A_manager_reads_comments_but_does_not_answer()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var company = scenario.CompanyOfA.TenantId;
        // the comments are of the plan, for the manager as for the company's administrator
        Assert.True((int)await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put, $"/api/platform/companies/{company:D}/plan", new { plan = "Diamante" }) < 300);

        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/learning/participation", company: company));
        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/comments", company: company));
        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/video-likes", company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/comments/1/replies",
            new { text = "oi" }, company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Put, "/api/admin/comments/settings",
            new { }, company: company));
    }

    [DockerFact]
    public async Task A_manager_reads_what_people_asked_but_not_the_support()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var company = scenario.CompanyOfA.TenantId;
        Assert.True((int)await PartnerScenario.StatusOf(scenario.Operator, HttpMethod.Put, $"/api/platform/companies/{company:D}/plan", new { plan = "Diamante" }) < 300);

        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/chat/state", company: company));
        Assert.Equal(HttpStatusCode.OK, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/help/requests", company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get, "/api/admin/help/support", company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/help/requests/1/messages",
            new { text = "oi" }, company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/help/support",
            new { subject = "plano", text = "oi" }, company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/chat/messages",
            new { text = "oi" }, company: company));
    }

    [DockerFact]
    public async Task A_manager_invites_but_does_not_remove_administrators()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var company = scenario.CompanyOfA.TenantId;
        Guid admin;
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
            admin = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Users.IgnoreQueryFilters()
                .Where(user => user.TenantId == company && user.EmployeeIdentifier == "client-admin").Select(user => user.Id).SingleAsync();

        Assert.Equal(HttpStatusCode.Created, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/users",
            new { loginIdentifier = "novo-admin", displayName = "Novo Admin", initialPassword = "NovoAdmin123", role = PlatformRoles.ClientAdmin },
            company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Delete, $"/api/admin/users/{admin}/administrator",
            company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Put, $"/api/admin/users/{admin}/status",
            new { isActive = false }, company: company));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/admin/users/delete",
            new { userIds = new[] { admin } }, company: company));
    }

    [DockerFact]
    public async Task A_manager_never_reaches_the_quality_monitor()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        foreach (var path in new[] { "/api/platform/playback-quality", "/api/platform/dashboard", "/api/platform/companies" })
        {
            Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get, path));
            Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get, path, company: scenario.CompanyOfA.TenantId));
        }
    }

    [DockerFact]
    public async Task What_a_page_tells_of_itself_is_heard_at_the_partner_s_address()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        Assert.Equal(HttpStatusCode.NoContent, await PartnerScenario.StatusOf(manager, HttpMethod.Post, "/api/client-errors", new { kind = "error", message = "quebrou" }));
    }

    [DockerFact]
    public async Task A_picture_and_a_cover_are_read_in_a_company_of_the_partner_only()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");
        var (person, other) = (await PersonWithPictureAsync(scenario, scenario.CompanyOfA.TenantId), await PersonWithPictureAsync(scenario, scenario.CompanyOfB.TenantId));

        Task<HttpStatusCode> Picture(Guid of, Guid company) => PartnerScenario.StatusOf(manager, HttpMethod.Get, $"/api/profile/picture/{of}?company={company:D}");
        Assert.Equal(HttpStatusCode.OK, await Picture(person, scenario.CompanyOfA.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, await Picture(other, scenario.CompanyOfA.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, await Picture(other, scenario.CompanyOfB.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get, $"/api/profile/picture/{person}"));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Put, "/api/profile/picture", new { pictureBase64 = "" },
            company: scenario.CompanyOfA.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, await PartnerScenario.StatusOf(manager, HttpMethod.Get,
            $"/api/admin/training-editor/videos/{Guid.NewGuid()}/thumbnail?company={scenario.CompanyOfB.TenantId:D}"));
    }

    private static async Task<Guid> PersonWithPictureAsync(PartnerScenario scenario, Guid company)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var person = await db.Users.IgnoreQueryFilters().Where(user => user.TenantId == company).Select(user => user.Id).FirstAsync();
        db.UserPictures.Add(new UserPictureEntity { UserId = person, TenantId = company, Data = [1], Version = "v1", UpdatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        return person;
    }

    [DockerFact]
    public async Task A_file_of_the_company_is_read_by_the_cookie_but_nothing_is_written_by_it()
    {
        await using var scenario = await PartnerScenario.StartAsync();
        using var manager = await scenario.ManagerAsync(scenario.PartnerA, "parceiro-a", "gestor-a");

        async Task<HttpStatusCode> ByCookie(HttpMethod method, Guid company)
        {
            using var request = new HttpRequestMessage(method, "/api/admin/learning/participation");
            request.Headers.Add("Cookie", $"{PartnerDoors.CompanyCookie}={company:D}");
            using var response = await manager.SendAsync(request);
            return response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.OK, await ByCookie(HttpMethod.Get, scenario.CompanyOfA.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, await ByCookie(HttpMethod.Get, scenario.CompanyOfB.TenantId));
        Assert.NotEqual(HttpStatusCode.OK, await ByCookie(HttpMethod.Post, scenario.CompanyOfA.TenantId));
    }
}
