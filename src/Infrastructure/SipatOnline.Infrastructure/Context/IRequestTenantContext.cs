using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Context;

/// <summary>Whose request it is, for the middlewares that find it out; everyone else only reads it (<see cref="ITenantContext"/>).</summary>
public interface IRequestTenantContext : ITenantContext
{
    void SetCurrentTenant(TenantId tenantId);

    /// <summary>The request came to a partner's address: the partner is its tenant until its manager enters a company.</summary>
    void SetPartnerPortal(TenantId partnerId);

    /// <summary>The manager of the partner of this address works inside that company of the partner (checked by the caller).</summary>
    void EnterCompanyOfPartner(TenantId companyId);
}
