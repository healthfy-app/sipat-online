using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Endpoints.Participants;
using SipatOnline.Identity.Endpoints.Registry;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// People moved to a unit and a sector, one company at a time, the administrator included.
/// </summary>
public sealed class ParticipantPlacementApiTests : ParticipantProfileScene
{
    [DockerFact]
    public async Task Placement_MovesManyToSector()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "ana", "Ana Souza");
        await ProvisionAsync(admin, token, "bia", "Bia Souza");
        await ProvisionAsync(admin, token, "caio", "Caio Souza");
        var ana = await FindUserAsync(factory, "ana");
        var bia = await FindUserAsync(factory, "bia");

        var moved = await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id, bia.Id, ana.Id], "sector", sector.Id));

        Assert.Equal(2, moved.Changed);
        Assert.Equal(sector.Id, (await FindUserAsync(factory, "ana")).SectorId);
        Assert.Equal(sector.Id, (await FindUserAsync(factory, "bia")).SectorId);
        Assert.Null((await FindUserAsync(factory, "caio")).SectorId);
        Assert.NotEqual(ana.ConcurrencyStamp, (await FindUserAsync(factory, "ana")).ConcurrencyStamp);
        Assert.Equal(0, (await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id], "sector", sector.Id))).Changed);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.True(await db.AuditEntries.AnyAsync(entry => entry.Action == "identity.users.placement_changed" && entry.SubjectId == "sector:2"));
    }

    [DockerFact]
    public async Task Placement_NullRemovesSector()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var unit = await AddUnitAsync(admin, token, "Matriz");
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "ana", "Ana Souza");
        var ana = await FindUserAsync(factory, "ana");
        await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id], "sector", sector.Id));
        await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id], "unit", unit.Id));

        var result = await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id], "sector", null));

        Assert.Equal(1, result.Changed);
        var saved = await FindUserAsync(factory, "ana");
        Assert.Null(saved.SectorId);
        Assert.Equal(unit.Id, saved.UnitId);
    }

    [DockerFact]
    public async Task Placement_IgnoresOtherCompanyIds()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "ana", "Ana Souza");
        var ana = await FindUserAsync(factory, "ana");
        var strangerId = await AddOtherCompanyParticipantAsync(factory);

        var result = await PlaceAsync(admin, token, new ChangePlacementRequest([ana.Id, strangerId, Guid.NewGuid()], "sector", sector.Id));

        Assert.Equal(1, result.Changed);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.Null((await db.Users.AsNoTracking().SingleAsync(user => user.Id == strangerId)).SectorId);

        using var tooMany = await SendJsonAsync(admin, HttpMethod.Put, "/api/admin/users/placement",
            new ChangePlacementRequest(Enumerable.Range(0, 2001).Select(_ => Guid.NewGuid()).ToArray(), "sector", null), token);
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
    }

    [DockerFact]
    public async Task TheRecordOfAnAdministrator_IsCorrectedAndPlacedLikeAnyOther()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "ana", "Ana Souza");
        var ana = await FindUserAsync(factory, "ana");
        var root = await FindUserAsync(factory, "admin-root");

        var result = await PlaceAsync(admin, token, new ChangePlacementRequest([root.Id, ana.Id], "sector", sector.Id));

        Assert.Equal(2, result.Changed);
        Assert.Equal(sector.Id, (await FindUserAsync(factory, "admin-root")).SectorId);
        using var response = await SendJsonAsync(admin, HttpMethod.Put, $"/api/admin/users/{root.Id:D}/profile",
            new ChangeProfileRequest("999", "a@x.com", null, null, null), token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("999", (await FindUserAsync(factory, "admin-root")).RegistrationNumber);
        // the account is not: the login and the password of an administrator are the operation's
        using var login = await SendJsonAsync(admin, HttpMethod.Put, $"/api/admin/users/{root.Id:D}/login", new { loginIdentifier = "outra" }, token);
        Assert.Equal(HttpStatusCode.Conflict, login.StatusCode);
        Assert.Contains("identity.self", await login.Content.ReadAsStringAsync());
    }

    private static async Task<PlacementResult> PlaceAsync(HttpClient client, string token, ChangePlacementRequest body)
    {
        using var response = await SendJsonAsync(client, HttpMethod.Put, "/api/admin/users/placement", body, token);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var result = await response.Content.ReadFromJsonAsync<PlacementResult>();
        Assert.NotNull(result);
        return result;
    }

    private static async Task<RegistryItem> AddUnitAsync(HttpClient client, string token, string name)
    {
        using var response = await SendJsonAsync(client, HttpMethod.Post, "/api/admin/registry/units", new AddRegistryItemsRequest([name]), token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var registry = await response.Content.ReadFromJsonAsync<CompanyRegistry>();
        Assert.NotNull(registry);
        return registry.Units.Single();
    }

    private static async Task<Guid> AddOtherCompanyParticipantAsync(SipatOnlineApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var role = await db.Roles.SingleAsync(item => item.NormalizedName == PlatformRoles.Participant.ToUpperInvariant());
        var id = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        db.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Key = "other-company",
            Name = "Other company",
            PrimaryColor = SipatOnline.Tenancy.Domain.Tenants.TenantBranding.DefaultPrimaryColor,
            SecondaryColor = SipatOnline.Tenancy.Domain.Tenants.TenantBranding.DefaultSecondaryColor,
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        });
        db.Users.Add(new PlatformIdentityUser
        {
            Id = id,
            UserName = $"account-{id:N}",
            TenantId = tenantId,
            EmployeeIdentifier = "outra",
            NormalizedEmployeeIdentifier = "OUTRA",
            DisplayName = "Outra Empresa",
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        });
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = role.Id });
        await db.SaveChangesAsync();
        return id;
    }
}
