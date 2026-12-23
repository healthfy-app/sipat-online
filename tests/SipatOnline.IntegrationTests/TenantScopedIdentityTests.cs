using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

public sealed class TenantScopedIdentityTests
{
    [DockerFact]
    public async Task LoginIdentifier_IsUniqueWithinTenantAndReusableAcrossTenants()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();

        await using var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var cancellationToken = CancellationToken.None;

        await services.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);

        var dbContext = services.GetRequiredService<PlatformDbContext>();
        var firstTenantId = new TenantId(SipatOnlineApiFactory.DefaultTenantId);
        var secondTenantId = TenantId.New();
        await dbContext.Tenants.AddAsync(
            new TenantEntity
            {
                Id = secondTenantId.Value,
                Key = "second-tenant",
                Name = "Second tenant",
                PrimaryColor = TenantBranding.DefaultPrimaryColor,
                SecondaryColor = TenantBranding.DefaultSecondaryColor,
                CreatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            },
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var userStore = services.GetRequiredService<IUserAccountStore>();
        var firstUser = CreateUser(firstTenantId, "Employee-007", "Alex Participant");
        var firstCreation = await userStore.CreateAsync(
            firstUser,
            "ValidPassword123",
            PlatformRoles.Participant,
            cancellationToken);
        Assert.True(firstCreation.IsSuccess);

        var duplicate = await userStore.CreateAsync(
            CreateUser(firstTenantId, "employee-007", "Duplicate Identifier"),
            "ValidPassword123",
            PlatformRoles.Participant,
            cancellationToken);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("identity.login_identifier.duplicate", duplicate.Error.Code);

        var secondUser = CreateUser(secondTenantId, "EMPLOYEE-007", "Other Tenant User");
        var secondCreation = await userStore.CreateAsync(
            secondUser,
            "ValidPassword123",
            PlatformRoles.Participant,
            cancellationToken);
        Assert.True(secondCreation.IsSuccess, secondCreation.IsSuccess ? null : secondCreation.Error.Code);

        Assert.NotNull(await userStore.FindAsync(firstTenantId, firstUser.Id, cancellationToken));
        Assert.Null(await userStore.FindAsync(secondTenantId, firstUser.Id, cancellationToken));

        var firstUserEntity = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == firstUser.Id.Value, cancellationToken);
        Assert.StartsWith("account-", firstUserEntity.UserName, StringComparison.Ordinal);
        Assert.DoesNotContain("EMPLOYEE-007", firstUserEntity.UserName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Who takes care of a company is kept alone: a company turned off after it was read is not turned on again.</summary>
    [DockerFact]
    public async Task Partner_of_a_company_is_kept_without_undoing_another_change()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();

        await using var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var cancellationToken = CancellationToken.None;
        await services.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);

        var tenantStore = services.GetRequiredService<ITenantStore>();
        var tenantId = new TenantId(SipatOnlineApiFactory.DefaultTenantId);
        var partner = Tenant.CreatePartner("revenda-teste", "Revenda Teste", "11.222.333/0001-81", DateTimeOffset.UtcNow).Value;
        Assert.True((await tenantStore.AddAsync(partner, cancellationToken)).IsSuccess);
        var company = await tenantStore.FindAsync(tenantId, cancellationToken);
        Assert.NotNull(company);
        Assert.True(company.IsActive);

        await services.GetRequiredService<PlatformDbContext>().Tenants.Where(tenant => tenant.Id == tenantId.Value)
            .ExecuteUpdateAsync(set => set.SetProperty(tenant => tenant.IsActive, false), cancellationToken);
        Assert.True(company.LinkToPartner(partner).IsSuccess);
        Assert.True((await tenantStore.SavePartnerAsync(company, cancellationToken)).IsSuccess);

        var reloaded = await tenantStore.FindAsync(tenantId, cancellationToken);
        Assert.NotNull(reloaded);
        Assert.Equal(partner.Id, reloaded.PartnerId);
        Assert.False(reloaded.IsActive);
    }

    private static User CreateUser(TenantId tenantId, string identifier, string displayName)
    {
        var result = User.Create(
            tenantId,
            identifier,
            displayName,
            DateTimeOffset.UtcNow);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
