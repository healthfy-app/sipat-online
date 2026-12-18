using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure;

public interface IRequestTenantContext : ITenantContext
{
    void SetCurrentTenant(TenantId tenantId);

    /// <summary>The request came to a partner's address: the partner is its tenant until its manager enters a company.</summary>
    void SetPartnerPortal(TenantId partnerId);

    /// <summary>The manager of the partner of this address works inside that company of the partner (checked by the caller).</summary>
    void EnterCompanyOfPartner(TenantId companyId);
}

public sealed class RequestTenantContext : IRequestTenantContext
{
    public TenantId? CurrentTenantId { get; private set; }

    public TenantId? PartnerPortalId { get; private set; }

    public void SetCurrentTenant(TenantId tenantId)
    {
        if (tenantId.IsEmpty)
        {
            throw new ArgumentException("A non-empty tenant ID is required.", nameof(tenantId));
        }

        if (CurrentTenantId is not null)
        {
            throw new InvalidOperationException("The request tenant has already been resolved.");
        }

        CurrentTenantId = tenantId;
    }

    public void SetPartnerPortal(TenantId partnerId)
    {
        SetCurrentTenant(partnerId);
        PartnerPortalId = partnerId;
    }

    public void EnterCompanyOfPartner(TenantId companyId)
    {
        if (companyId.IsEmpty) throw new ArgumentException("A non-empty company ID is required.", nameof(companyId));
        if (PartnerPortalId is null || CurrentTenantId != PartnerPortalId)
            throw new InvalidOperationException("Only the request at a partner's address enters one of its companies, once.");
        CurrentTenantId = companyId;
    }
}
