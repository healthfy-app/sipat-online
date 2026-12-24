using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Who may read the lists of the company, and who may change them.</summary>
public sealed class RegistryAccess(ICompanyReach companyReach, ITenantContext tenantContext)
{
    /// <summary>Whoever administers the company, or some unit of it.</summary>
    public async Task<Result<RegistryCaller>> ReaderAsync(CancellationToken cancellationToken)
    {
        if (Tenant() is not { } tenant) return RegistryErrors.CompanyRequired;
        var reach = await companyReach.CurrentAsync(cancellationToken);
        return reach.Manages ? Result<RegistryCaller>.Success(new RegistryCaller(tenant, reach)) : RegistryErrors.CannotRead;
    }

    /// <summary>The lists are the whole company's: only who reaches all of it changes them.</summary>
    public async Task<Result<RegistryCaller>> CompanyAsync(CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        return reach.WholeCompany ? Caller(reach) : RegistryErrors.AdministratorOnly;
    }

    /// <summary>What is inside a unit is also its coordinators'; another unit is as if it did not exist.</summary>
    public async Task<Result<RegistryCaller>> UnitAsync(Guid unitId, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        return !reach.Manages ? RegistryErrors.CannotChange
            : reach.Covers(unitId) ? Caller(reach)
            : RegistryErrors.NotFound;
    }

    private Result<RegistryCaller> Caller(CompanyReach reach) =>
        Tenant() is { } tenant ? Result<RegistryCaller>.Success(new RegistryCaller(tenant, reach)) : RegistryErrors.CompanyRequired;

    private TenantId? Tenant() => tenantContext.CurrentTenantId is { IsEmpty: false } tenant ? tenant : null;
}
