using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Context;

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
