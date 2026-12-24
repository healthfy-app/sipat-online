using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;
using static SipatOnline.IntegrationTests.Support.Antiforgery;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The portal of each subdomain, its cookie that holds only there and the session that says who is signed in.
/// </summary>
public sealed class TenantSessionApiTests : IdentityScene
{
    [DockerFact]
    public async Task TenantPortal_ResolvesBrandingBySubdomainAndRejectsUnknownOrInactiveTenants()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);
        await AddTenantAsync(factory, "second-tenant", isActive: true);
        await AddTenantAsync(factory, "inactive-tenant", isActive: false);

        using var client = CreateClient(factory);
        using var tenantResponse = await client.GetAsync(
            "https://second-tenant.localhost/api/tenant/branding");
        Assert.Equal(HttpStatusCode.OK, tenantResponse.StatusCode);
        var branding = await tenantResponse.Content.ReadFromJsonAsync<TenantBrandingResponse>();
        Assert.NotNull(branding);
        Assert.Equal("second-tenant", branding.TenantKey);

        using var unknownTenantResponse = await client.GetAsync(
            "https://unknown-tenant.localhost/api/tenant/branding");
        Assert.Equal(HttpStatusCode.NotFound, unknownTenantResponse.StatusCode);

        using var inactiveTenantResponse = await client.GetAsync(
            "https://inactive-tenant.localhost/api/tenant/branding");
        Assert.Equal(HttpStatusCode.NotFound, inactiveTenantResponse.StatusCode);

        using var reservedHostResponse = await client.GetAsync(
            "https://api.localhost/api/tenant/branding");
        Assert.Equal(HttpStatusCode.NotFound, reservedHostResponse.StatusCode);
    }

    [DockerFact]
    public async Task AuthenticatedCookie_CannotBeReusedForAnotherTenantHost()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);
        await AddTenantAsync(factory, "second-tenant", isActive: true);

        using var client = CreateClient(factory);
        var token = await GetAntiforgeryTokenAsync(client);
        using var loginResponse = await SendJsonWithAntiforgeryAsync(
            client,
            HttpMethod.Post,
            "/api/identity/login",
            new LoginRequest("admin-root", "AdminPassword123"),
            token);
        Assert.Equal(HttpStatusCode.NoContent, loginResponse.StatusCode);

        var authCookie = Assert.Single(
            loginResponse.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-SipatOnline.Auth=", StringComparison.Ordinal))
            .Split(';', 2)[0];
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://second-tenant.localhost/api/admin/users/participants");
        request.Headers.Add("Cookie", authCookie);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [DockerFact]
    public async Task IdentitySession_ReturnsTheCurrentUserTheirLevelAndWhatTheyMayDo()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);

        using var client = CreateClient(factory);
        await SignInAdminAsync(client);

        using var response = await client.GetAsync("/api/identity/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<IdentitySessionResponse>();
        Assert.NotNull(session);
        Assert.Equal("admin-root", session.LoginIdentifier);
        Assert.Equal(CompanyLevel.Administrator, session.Level);
        Assert.Empty(session.Coordinates);
        Assert.Equal(new SessionCan(Learn: true, Manage: true, WholeCompany: true, Delegate: true, Operate: false), session.Can);
    }

    private static async Task AddTenantAsync(
        SipatOnlineApiFactory factory,
        string key,
        bool isActive)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var tenant = Tenant.Create(key, key, DateTimeOffset.UtcNow);
        Assert.True(tenant.IsSuccess);
        dbContext.Tenants.Add(new TenantEntity
        {
            Id = tenant.Value.Id.Value,
            Key = tenant.Value.Key.Value,
            Name = tenant.Value.Name.Value,
            PrimaryColor = tenant.Value.Branding.PrimaryColor.Value,
            SecondaryColor = tenant.Value.Branding.SecondaryColor.Value,
            CreatedAt = tenant.Value.CreatedAt,
            IsActive = isActive
        });
        await dbContext.SaveChangesAsync();
    }
}
