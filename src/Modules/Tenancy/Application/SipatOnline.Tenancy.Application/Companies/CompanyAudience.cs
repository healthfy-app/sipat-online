using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// Whose companies the pages of many companies show: at a partner's address its manager (or the operation seeing as it)
/// reads the partner's companies; the operation at its own address reads every company; anyone else reads none.
/// </summary>
public sealed class CompanyAudience(ITenantContext tenant, ICurrentActor actor, PartnerReach partner, IPartnerReports reports) : ICompanyAudience
{
    public async Task<CompanyScope?> ScopeAsync(CancellationToken cancellationToken)
    {
        var found = partner.Partner();
        if (found.IsSuccess) return CompanyScope.Of(await reports.CompanyIdsAsync(found.Value, cancellationToken));
        return PlatformOperation.IsAsking(actor, tenant) ? CompanyScope.Every : null;
    }
}
