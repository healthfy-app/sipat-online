using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Endpoints.UserManagement;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Domain.Tenants;
using static SipatOnline.IntegrationTests.Support.Antiforgery;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The accounts an administrator creates and disables, with authorization, antiforgery and one company at a time.
/// </summary>
public sealed class UserManagementApiTests : IdentityScene
{
    [DockerFact]
    public async Task UserManagement_RequiresAuthorizationAndAntiforgery_AndIsTenantScoped()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);
        await AddUserInOtherTenantAsync(factory);

        using var anonymousClient = CreateClient(factory);
        var anonymousResponse = await anonymousClient.GetAsync("/api/admin/users/participants");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var adminClient = CreateClient(factory);
        await SignInAdminAsync(adminClient);

        var csrfToken = await GetAntiforgeryTokenAsync(adminClient);
        using var createWithoutToken = new HttpRequestMessage(HttpMethod.Post, "/api/admin/users")
        {
            Content = JsonContent.Create(
                new ProvisionUserRequest(
                    "Missing-Csrf",
                    "Missing CSRF",
                    "ParticipantPass123",
                    PlatformRoles.Participant))
        };
        var csrfResponse = await adminClient.SendAsync(createWithoutToken);
        Assert.Equal(HttpStatusCode.BadRequest, csrfResponse.StatusCode);

        var listResponse = await adminClient.GetAsync("/api/admin/users/participants?offset=0&limit=20");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<UserListResponse>();
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal("admin-root", Assert.Single(page.Items).LoginIdentifier);

        var invalidPageResponse = await adminClient.GetAsync("/api/admin/users/participants?limit=1001");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPageResponse.StatusCode);
    }

    [DockerFact]
    public async Task UserManagement_ProvisionsAndDisablesParticipantAccount()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);

        using var adminClient = CreateClient(factory);
        await SignInAdminAsync(adminClient);
        var adminToken = await GetAntiforgeryTokenAsync(adminClient);
        var provisionResponse = await SendJsonWithAntiforgeryAsync(
            adminClient,
            HttpMethod.Post,
            "/api/admin/users",
            new ProvisionUserRequest(
                "Employee-123",
                "Alex Participant",
                "ParticipantPass123",
                PlatformRoles.Participant),
            adminToken);
        Assert.Equal(HttpStatusCode.Created, provisionResponse.StatusCode);
        var createdUser = await provisionResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(createdUser);

        using var participantClient = CreateClient(factory);
        await SignInAsync(participantClient, "Employee-123", "ParticipantPass123");

        adminToken = await GetAntiforgeryTokenAsync(adminClient);
        var renameResponse = await SendJsonWithAntiforgeryAsync(
            adminClient,
            HttpMethod.Put,
            $"/api/admin/users/{createdUser.Id:D}/display-name",
            new ChangeDisplayNameRequest("Alex Updated"),
            adminToken);
        Assert.Equal(HttpStatusCode.OK, renameResponse.StatusCode);

        adminToken = await GetAntiforgeryTokenAsync(adminClient);
        var disableResponse = await SendJsonWithAntiforgeryAsync(
            adminClient,
            HttpMethod.Put,
            $"/api/admin/users/{createdUser.Id:D}/status",
            new ChangeUserStatusRequest(false),
            adminToken);
        Assert.Equal(HttpStatusCode.OK, disableResponse.StatusCode);

        using var disabledParticipantClient = CreateClient(factory);
        var loginToken = await GetAntiforgeryTokenAsync(disabledParticipantClient);
        var loginResponse = await SendJsonWithAntiforgeryAsync(
            disabledParticipantClient,
            HttpMethod.Post,
            "/api/identity/login",
            new LoginRequest("Employee-123", "ParticipantPass123"),
            loginToken);
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
    }

    private static async Task AddUserInOtherTenantAsync(SipatOnlineApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<PlatformDbContext>();
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        dbContext.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Key = "other-tenant",
            Name = "Other Tenant",
            PrimaryColor = TenantBranding.DefaultPrimaryColor,
            SecondaryColor = TenantBranding.DefaultSecondaryColor,
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        });
        await dbContext.SaveChangesAsync();

        var userResult = User.Create(
            new TenantId(tenantId),
            "Other-Employee",
            "Other Tenant User",
            DateTimeOffset.UtcNow);
        Assert.True(userResult.IsSuccess);
        var creationResult = await services.GetRequiredService<IUserAccountStore>().CreateAsync(
            userResult.Value,
            "ParticipantPass123",
            PlatformRoles.Participant,
            CancellationToken.None);
        Assert.True(creationResult.IsSuccess);
    }
}
