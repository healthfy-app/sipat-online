using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Provisioning;

public sealed record TenantSummary(
    Guid Id,
    string Key,
    string Name,
    DateTimeOffset CreatedAt,
    bool IsActive)
{
    public static TenantSummary Of(Tenant tenant) =>
        new(tenant.Id.Value, tenant.Key.Value, tenant.Name.Value, tenant.CreatedAt, tenant.IsActive);
}
