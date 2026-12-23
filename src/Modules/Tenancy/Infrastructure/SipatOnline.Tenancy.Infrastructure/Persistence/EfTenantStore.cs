using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfTenantStore(
    PlatformDbContext dbContext, TenantHostCache hostCache, CompanyAccessCache accessCache, AfterCommit afterCommit) : ITenantStore
{
    public async Task<Tenant?> FindAsync(TenantId tenantId, CancellationToken cancellationToken)
    {
        var entity = await WithoutImages(dbContext.Tenants.Where(tenant => tenant.Id == tenantId.Value))
            .SingleOrDefaultAsync(cancellationToken);

        return entity is null ? null : Reconstitute(entity);
    }

    public async Task<Tenant?> FindByKeyAsync(
        TenantKey tenantKey,
        CancellationToken cancellationToken)
    {
        var entity = await WithoutImages(dbContext.Tenants.Where(tenant => tenant.Key == tenantKey.Value))
            .SingleOrDefaultAsync(cancellationToken);

        return entity is null ? null : Reconstitute(entity);
    }

    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
    {
        var tenants = await WithoutImages(dbContext.Tenants.Companies())
            .OrderBy(tenant => tenant.Name)
            .ThenBy(tenant => tenant.Id)
            .ToListAsync(cancellationToken);

        return tenants.Select(Reconstitute).ToArray();
    }

    public async Task<Result<Tenant>> AddAsync(
        Tenant tenant,
        CancellationToken cancellationToken)
    {
        var entity = ToEntity(tenant);
        dbContext.Tenants.Add(entity);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            afterCommit.Run(() => hostCache.Forget(entity.Key));
            return Result<Tenant>.Success(tenant);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Tenants_Key"
            })
        {
            dbContext.Entry(entity).State = EntityState.Detached;
            return Result<Tenant>.Failure(TenancyErrors.KeyDuplicate);
        }
    }

    // The company is looked up on every request (tenant resolution): never bring the portal logo,
    // the banner or the certificate logo along, they are megabytes nobody reads here.
    private static IQueryable<TenantEntity> WithoutImages(IQueryable<TenantEntity> tenants) =>
        tenants.AsNoTracking().Select(tenant => new TenantEntity
        {
            Id = tenant.Id,
            Key = tenant.Key,
            Name = tenant.Name,
            LogoReference = tenant.LogoReference,
            PrimaryColor = tenant.PrimaryColor,
            SecondaryColor = tenant.SecondaryColor,
            CustomDomain = tenant.CustomDomain,
            CreatedAt = tenant.CreatedAt,
            IsActive = tenant.IsActive,
            Plan = tenant.Plan,
            Kind = tenant.Kind,
            PartnerId = tenant.PartnerId,
            Cnpj = tenant.Cnpj
        });

    private static Tenant Reconstitute(TenantEntity entity)
    {
        var branding = TenantBranding.Reconstitute(
            entity.LogoReference,
            entity.PrimaryColor,
            entity.SecondaryColor,
            entity.CustomDomain);
        if (!branding.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Tenant {entity.Id:D} has invalid persisted branding: {branding.Error.Code}.");
        }

        var tenant = Tenant.Reconstitute(
            new TenantId(entity.Id),
            entity.Key,
            entity.Name,
            branding.Value,
            entity.CreatedAt,
            entity.IsActive,
            (TenantKind)entity.Kind,
            entity.PartnerId is { } partner ? new TenantId(partner) : null,
            entity.Cnpj);
        if (!tenant.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Tenant {entity.Id:D} has invalid persisted data: {tenant.Error.Code}.");
        }

        return tenant.Value;
    }

    private static TenantEntity ToEntity(Tenant tenant) =>
        new()
        {
            Id = tenant.Id.Value,
            Key = tenant.Key.Value,
            Name = tenant.Name.Value,
            LogoReference = tenant.Branding.LogoReference,
            PrimaryColor = tenant.Branding.PrimaryColor.Value,
            SecondaryColor = tenant.Branding.SecondaryColor.Value,
            CustomDomain = tenant.Branding.CustomDomain,
            CreatedAt = tenant.CreatedAt,
            IsActive = tenant.IsActive,
            Kind = (int)tenant.Kind,
            PartnerId = tenant.PartnerId?.Value,
            Cnpj = tenant.Cnpj?.Value
        };

    public Task<Result<Done>> TrySaveAsync(Tenant tenant, CancellationToken cancellationToken) =>
        PartnerDemoIndex.SaveAsync(() => SaveAsync(tenant, cancellationToken));

    public async Task SaveAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Tenants
            .SingleOrDefaultAsync(item => item.Id == tenant.Id.Value, cancellationToken);
        if (entity is null)
        {
            throw new InvalidOperationException($"Tenant {tenant.Id.Value:D} was not found for update.");
        }

        entity.Name = tenant.Name.Value;
        entity.LogoReference = tenant.Branding.LogoReference;
        entity.PrimaryColor = tenant.Branding.PrimaryColor.Value;
        entity.SecondaryColor = tenant.Branding.SecondaryColor.Value;
        entity.CustomDomain = tenant.Branding.CustomDomain;
        entity.IsActive = tenant.IsActive;
        entity.PartnerId = tenant.PartnerId?.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        afterCommit.Run(() =>
        {
            hostCache.Forget(entity.Key);
            // the name a closed company's refusal says is the new one from the next request
            accessCache.Forget(entity.Id);
        });
    }
}
