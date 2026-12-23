using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Which partners there are, and which companies each takes care of now. Read at every request that depends on it.</summary>
public interface IPartnerDirectory
{
    /// <summary>Whether that tenant is a partner, turned off or not.</summary>
    Task<bool> ExistsAsync(TenantId partner, CancellationToken cancellationToken);

    /// <summary>Whether the company is one of the partner's, with both of them active.</summary>
    Task<bool> TakesCareOfAsync(TenantId partner, TenantId company, CancellationToken cancellationToken);
}
