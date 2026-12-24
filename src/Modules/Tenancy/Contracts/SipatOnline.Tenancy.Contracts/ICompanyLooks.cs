using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Contracts;

/// <summary>
/// How a company looks to its people, for what another module draws with its identity: its own logo and colour where the
/// plan has them, the standard ones where it does not, as in its portal.
/// </summary>
public interface ICompanyLooks
{
    Task<CompanyLook> ShownAsync(TenantId company, CancellationToken cancellationToken);
}
