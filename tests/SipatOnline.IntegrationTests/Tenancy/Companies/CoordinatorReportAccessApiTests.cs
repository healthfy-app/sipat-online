using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.UserManagement;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Certificates;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Tenancy.Endpoints.Appearance;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// A coordinator reads the reports of their unit and reaches neither the company nor another unit.
/// </summary>
public sealed class CoordinatorReportAccessApiTests : CompanyAccessScene
{
    [DockerFact]
    public async Task Coordinator_ReadsTheReportsOfTheirUnitButReachesNeitherTheCompanyNorAnother()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var owner = Client(factory, "ops.localhost");
        await LoginAsync(owner, "platform-operator", "PlatformPassword123", true);
        using var provision = await MutateAsync(owner, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(SipatOnlineApiFactory.DefaultTenantId,
                "report-coordinator", "Report Coordinator", "CoordinatorPassword123", "Participant"));
        Assert.Equal(HttpStatusCode.Created, provision.StatusCode);
        var coordinatorId = (await provision.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var otherCompany = await CreateCompanyAsync(owner, "other-reports");
        using var otherParticipantResponse = await MutateAsync(owner, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(otherCompany.Id, "other-participant", "Other Participant", "ParticipantPassword123", "Participant"));
        Assert.Equal(HttpStatusCode.Created, otherParticipantResponse.StatusCode);
        var otherParticipant = await otherParticipantResponse.Content.ReadFromJsonAsync<JsonElement>();

        // the operation, inside the company, makes a unit of two people and gives it to one of them
        owner.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, SipatOnlineApiFactory.DefaultTenantId.ToString());
        var everyone = await owner.GetFromJsonAsync<UserListResponse>("/api/admin/users/participants?limit=100");
        var participant = Assert.Single(everyone!.Items, item => item.LoginIdentifier == "participant-demo");
        using var unitResponse = await MutateAsync(owner, HttpMethod.Post, "/api/admin/registry/units", new { names = new[] { "Vila Velha" } });
        var unit = (await unitResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("units")[0].GetProperty("id").GetGuid();
        Guid[] people = [participant.Id, coordinatorId];
        using var placed = await MutateAsync(owner, HttpMethod.Put, "/api/admin/users/placement", new { userIds = people, field = "unit", valueId = unit });
        Assert.Equal(HttpStatusCode.OK, placed.StatusCode);
        using var delegated = await MutateAsync(owner, HttpMethod.Put, $"/api/admin/users/{coordinatorId}/coordination", new { unitIds = new[] { unit } });
        Assert.Equal(HttpStatusCode.OK, delegated.StatusCode);
        owner.DefaultRequestHeaders.Remove(PlatformCompanyContextMiddleware.HeaderName);

        using var coordinator = Client(factory, "integration-test.localhost");
        await LoginAsync(coordinator, "report-coordinator", "CoordinatorPassword123");
        var session = await coordinator.GetFromJsonAsync<JsonElement>("/api/identity/session");
        Assert.Equal("Coordinator", session.GetProperty("level").GetString());
        Assert.Equal("Vila Velha", Assert.Single(session.GetProperty("coordinates").EnumerateArray()).GetProperty("name").GetString());
        var participants = await coordinator.GetFromJsonAsync<UserListResponse>("/api/admin/users/participants");
        Assert.NotNull(participants);
        Assert.Equal(people.Order(), participants.Items.Select(item => item.Id).Order());
        Assert.Equal((CompanyLevel.Collaborator, AccountPower.Account), participants.Items.Where(item => item.Id == participant.Id).Select(item => (item.Level, item.Power)).Single());
        Assert.Equal((CompanyLevel.Coordinator, AccountPower.See), participants.Items.Where(item => item.Id == coordinatorId).Select(item => (item.Level, item.Power)).Single());
        var progress = await coordinator.GetFromJsonAsync<JsonElement[]>("/api/admin/learning/participation");
        Assert.NotNull(progress);
        Assert.NotEmpty(progress);
        Assert.All(progress, item => Assert.Contains(item.GetProperty("participantId").GetGuid(), people));
        Assert.Equal(HttpStatusCode.OK, (await coordinator.GetAsync($"/api/admin/learning/participants/{participant.Id}/outcomes")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await coordinator.GetAsync(
            $"/api/admin/learning/participants/{otherParticipant.GetProperty("id").GetGuid()}/outcomes")).StatusCode);
        var ownCertificate = Guid.NewGuid();
        var foreignCertificate = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            foreach (var (id, tenantId, userId) in new[]
            {
                (ownCertificate, SipatOnlineApiFactory.DefaultTenantId, participant.Id),
                (foreignCertificate, otherCompany.Id, otherParticipant.GetProperty("id").GetGuid())
            })
            {
                var snapshot = new ParticipationCertificate(id, tenantId, userId, Guid.NewGuid(),
                    "Participant", "Company", "SIPAT", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1),
                    60000, DateTimeOffset.UtcNow, true, "Runtime fixture");
                db.ParticipationCertificates.Add(new ParticipationCertificateEntity
                {
                    Id = id,
                    TenantId = tenantId,
                    ParticipantId = userId,
                    SipatEventId = snapshot.SipatEventId,
                    SnapshotJson = JsonSerializer.Serialize(snapshot)
                });
            }
            await db.SaveChangesAsync();
        }
        using var certificatePdf = await coordinator.GetAsync($"/api/learning/certificates/{ownCertificate}/pdf");
        Assert.Equal(HttpStatusCode.OK, certificatePdf.StatusCode);
        Assert.Equal("application/pdf", certificatePdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await coordinator.GetAsync(
            $"/api/learning/certificates/{foreignCertificate}/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await coordinator.GetAsync("/api/admin/team")).StatusCode);
        // they take the trainings like anyone
        Assert.Equal(HttpStatusCode.OK, (await coordinator.GetAsync("/api/learning/tracks")).StatusCode);
        foreach (var (method, path, body) in new (HttpMethod, string, object)[]
        {
            (HttpMethod.Post, "/api/admin/users", new ProvisionUserRequest("blocked", "Blocked User", "PasswordBlocked123", "Participant")),
            (HttpMethod.Put, $"/api/admin/users/{participant.Id}/administrator", new { }),
            (HttpMethod.Put, $"/api/admin/users/{participant.Id}/coordination", new { unitIds = new[] { unit } }),
            (HttpMethod.Post, "/api/admin/registry/units", new { names = new[] { "Outra" } }),
            (HttpMethod.Put, "/api/tenant/branding/appearance", new TenantAppearanceRequest("#123456", "#FFFFFF")),
            (HttpMethod.Post, "/api/admin/sipats", new SipatEventDataRequest("Blocked", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1), []))
        })
        {
            using var response = await MutateAsync(coordinator, method, path, body);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        await AssertContextStatusAsync(coordinator, otherCompany.Id.ToString(), "/api/admin/learning/participation", HttpStatusCode.Forbidden);
        using var wrongHost = new HttpRequestMessage(HttpMethod.Get, "https://other-reports.localhost/api/admin/learning/participation");
        var authCookie = coordinator.DefaultRequestHeaders.GetValues("Cookie").Single();
        wrongHost.Headers.Add("Cookie", authCookie);
        using var wrongHostResponse = await Client(factory, "other-reports.localhost").SendAsync(wrongHost);
        Assert.Equal(HttpStatusCode.Forbidden, wrongHostResponse.StatusCode);

        using var participantClient = Client(factory, "integration-test.localhost");
        await LoginAsync(participantClient, "participant-demo", "ParticipantPassword123");
        Assert.Equal(HttpStatusCode.Forbidden, (await participantClient.GetAsync("/api/admin/learning/participation")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await participantClient.GetAsync("/api/learning/tracks")).StatusCode);
        using var participantBranding = await MutateAsync(participantClient, HttpMethod.Put,
            "/api/tenant/branding/appearance", new TenantAppearanceRequest("#123456", "#FFFFFF"));
        Assert.Equal(HttpStatusCode.Forbidden, participantBranding.StatusCode);
    }
}
