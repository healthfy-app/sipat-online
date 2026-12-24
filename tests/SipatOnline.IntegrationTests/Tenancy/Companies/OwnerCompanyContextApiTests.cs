using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Endpoints.UserManagement;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Endpoints.SipatEvents;
using SipatOnline.Tenancy.Endpoints.Appearance;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The owner chooses a company before changing it, and what they change and what is audited stay in it.
/// </summary>
public sealed class OwnerCompanyContextApiTests : CompanyAccessScene
{
    [DockerFact]
    public async Task OwnerCompanyContext_RequiresSelectionAndScopesChangesAndAudit()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var owner = Client(factory, "ops.localhost");
        await LoginAsync(owner, "platform-operator", "PlatformPassword123", true);
        var session = await owner.GetFromJsonAsync<JsonElement>("/api/platform/identity/session");
        var actorId = session.GetProperty("id").GetGuid().ToString();

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/admin/learning/participation")).StatusCode);
        await AssertContextStatusAsync(owner, "not-a-guid", "/api/admin/users/participants", HttpStatusCode.Forbidden);
        await AssertContextStatusAsync(owner, Guid.Empty.ToString(), "/api/admin/users/participants", HttpStatusCode.Forbidden);
        await AssertContextStatusAsync(owner, Guid.NewGuid().ToString(), "/api/admin/users/participants", HttpStatusCode.NotFound);
        await AssertContextStatusAsync(owner, SipatOnlineApiFactory.DefaultTenantId.ToString(),
            "/api/platform/companies", HttpStatusCode.Forbidden);
        await AssertContextStatusAsync(owner, SipatOnlineApiFactory.DefaultTenantId.ToString(),
            "/api/learning/tracks", HttpStatusCode.Forbidden);
        using (var repeated = new HttpRequestMessage(HttpMethod.Get, "/api/admin/users/participants"))
        {
            repeated.Headers.Add(PlatformCompanyContextMiddleware.HeaderName,
                new[] { SipatOnlineApiFactory.DefaultTenantId.ToString(), Guid.NewGuid().ToString() });
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(repeated)).StatusCode);
        }
        using (var tenantHost = Client(factory, "integration-test.localhost"))
        {
            tenantHost.DefaultRequestHeaders.Add("Cookie", owner.DefaultRequestHeaders.GetValues("Cookie").Single());
            Assert.Equal(HttpStatusCode.Forbidden, (await tenantHost.GetAsync("/api/admin/users/participants")).StatusCode);
            await AssertContextStatusAsync(tenantHost, SipatOnlineApiFactory.DefaultTenantId.ToString(),
                "/api/admin/users/participants", HttpStatusCode.Forbidden);
        }

        var company = await CreateCompanyAsync(owner, "context-company");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var inactive = await db.Tenants.SingleAsync(item => item.Id == company.Id);
            inactive.IsActive = false;
            await db.SaveChangesAsync();
        }
        await AssertContextStatusAsync(owner, company.Id.ToString(), "/api/admin/users/participants", HttpStatusCode.NotFound);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            (await db.Tenants.SingleAsync(item => item.Id == company.Id)).IsActive = true;
            await db.SaveChangesAsync();
        }

        owner.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, company.Id.ToString());
        var branding = await owner.GetFromJsonAsync<JsonElement>("/api/tenant/branding");
        Assert.Equal(company.Key, branding.GetProperty("tenantKey").GetString());
        var participants = await owner.GetFromJsonAsync<UserListResponse>("/api/admin/users/participants");
        Assert.NotNull(participants);
        // who administers the company is a collaborator of it, and their account is the operation's to change
        var administrator = Assert.Single(participants.Items);
        Assert.Equal((CompanyLevel.Administrator, AccountPower.Account), (administrator.Level, administrator.Power));

        using var created = await MutateAsync(owner, HttpMethod.Post, "/api/admin/users",
            new ProvisionUserRequest("owner-created", "Owner Created", "OwnerCreatedPassword123", "Participant"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var missingCsrf = await owner.PostAsJsonAsync("/api/admin/users",
            new ProvisionUserRequest("csrf-blocked", "Blocked User", "BlockedPassword123", "Participant"));
        Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        using var eventResponse = await MutateAsync(owner, HttpMethod.Post, "/api/admin/sipats",
            new SipatEventDataRequest("Owner SIPAT", null, DateTimeOffset.UtcNow.AddDays(1), DateTimeOffset.UtcNow.AddDays(2)));
        Assert.Equal(HttpStatusCode.Created, eventResponse.StatusCode);
        var sipat = await eventResponse.Content.ReadFromJsonAsync<SipatEventResponse>();
        Assert.NotNull(sipat);
        Assert.Equal(company.Id, sipat.TenantId);
        using var planResponse = await MutateAsync(owner, HttpMethod.Put, $"/api/admin/sipats/{sipat.Id}/plan",
            new { days = new[] { LaunchedTraining.Day("Owner Day", []) } });
        Assert.Equal(HttpStatusCode.OK, planResponse.StatusCode);
        using var brandingUpdate = await MutateAsync(owner, HttpMethod.Put, "/api/tenant/branding/appearance",
            new TenantAppearanceRequest("#123456", "#FFFFFF"));
        Assert.Equal(HttpStatusCode.OK, brandingUpdate.StatusCode);

        // the operator loads the HR sheet of this company from the operation portal
        using var imported = await MutateAsync(owner, HttpMethod.Post, "/api/admin/users/import",
            new SipatOnline.Identity.Endpoints.Import.ImportRequest(false,
                [new SipatOnline.Identity.Application.Import.ImportRow(2, "Bia Souza", "bia.import", null, null, null, null, null, "ImportPassword123")]));
        Assert.Equal(HttpStatusCode.OK, imported.StatusCode);
        Assert.Equal(1, (await imported.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("created").GetInt32());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var audit = await db.AuditEntries.Where(item => item.TenantId == company.Id &&
                item.Action == "sipat.plan.saved").SingleAsync();
            Assert.Equal(actorId, audit.ActorId);
            var person = await db.Users.AsNoTracking().SingleAsync(user => user.NormalizedEmployeeIdentifier == "BIA.IMPORT");
            Assert.Equal(company.Id, person.TenantId);
        }

        owner.DefaultRequestHeaders.Remove(PlatformCompanyContextMiddleware.HeaderName);
        owner.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, SipatOnlineApiFactory.DefaultTenantId.ToString());
        using var foreignPlan = await owner.GetAsync($"/api/admin/sipats/{sipat.Id}/plan");
        Assert.Equal(HttpStatusCode.NotFound, foreignPlan.StatusCode);
        var otherTrainings = (await owner.GetFromJsonAsync<JsonElement>("/api/admin/sipats")).GetProperty("items").EnumerateArray().ToArray();
        Assert.NotEmpty(otherTrainings);
        Assert.DoesNotContain(otherTrainings, item => item.GetProperty("id").GetGuid() == sipat.Id);
        using var foreignMutation = await MutateAsync(owner, HttpMethod.Post, $"/api/admin/sipats/{sipat.Id}/plan/launch", new { });
        Assert.Equal(HttpStatusCode.NotFound, foreignMutation.StatusCode);

        owner.DefaultRequestHeaders.Remove(PlatformCompanyContextMiddleware.HeaderName);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/platform/companies")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/admin/learning/participation")).StatusCode);

        using var anonymous = Client(factory, "ops.localhost");
        await AssertContextStatusAsync(anonymous, company.Id.ToString(), "/api/admin/learning/participation", HttpStatusCode.Forbidden);
    }
}
