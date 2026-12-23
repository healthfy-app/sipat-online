using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The administrator of a company being opened, whose account the Identity module makes.</summary>
public sealed class IdentityCompanyAdministrators(ICompanyAccounts accounts) : IInitialClientAdminProvisioner
{
    public Task<Result<Guid>> ProvisionAsync(
        TenantId tenantId, string? loginIdentifier, string? displayName, string? initialPassword, CancellationToken cancellationToken) =>
        accounts.OpenAdministratorAsync(tenantId.Value, loginIdentifier, displayName, initialPassword, cancellationToken);
}
