using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>What keeps a company with someone to administrate it, whoever changes its people.</summary>
public interface IAdministrationGuard
{
    /// <summary>
    /// One change at a time of who administrates the company, has access to it or takes care of a unit: two at once could
    /// leave it without an administrator, or both take the last place. Holds until the transaction ends.
    /// </summary>
    Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken);

    /// <summary>Whether someone active still administrates the company without these people.</summary>
    Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken);
}
