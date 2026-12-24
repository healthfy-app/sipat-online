using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

public interface ITenantContext
{
    /// <summary>The company the request runs in; null at the operation's address. Never an empty one: it is refused where it is set.</summary>
    TenantId? CurrentTenantId { get; }

    /// <summary>
    /// The partner whose address the request came to; null at a company's address and at the operation's. When its manager is
    /// inside one of its companies, <see cref="CurrentTenantId"/> is that company and this is still the partner.
    /// </summary>
    TenantId? PartnerPortalId => null;
}
