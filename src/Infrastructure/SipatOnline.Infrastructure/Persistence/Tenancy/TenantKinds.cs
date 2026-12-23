namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>
/// Which tenants are companies and which are partners. Every list of companies starts with <see cref="Companies"/>: a partner
/// has no trainings nor participants, and the operation never counts it as a client.
/// </summary>
public static class TenantKinds
{
    public const int Company = 0;
    public const int Partner = 1;

    public static IQueryable<TenantEntity> Companies(this IQueryable<TenantEntity> tenants) =>
        tenants.Where(tenant => tenant.Kind == Company);

    public static IQueryable<TenantEntity> Partners(this IQueryable<TenantEntity> tenants) =>
        tenants.Where(tenant => tenant.Kind == Partner);
}
