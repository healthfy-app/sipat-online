using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// A partner's manager changes the look of the partner's own address, by the same rules as a company's. Inside one of its
/// companies it is not this page: there the look is the company's, and its administrator changes it.
/// </summary>
public sealed class ChangePartnerAppearance(ITenantContext tenant, IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse> change)
    : IUseCase<ChangePartnerAppearanceCommand, TenantBrandingResponse>
{
    public async Task<Result<TenantBrandingResponse>> HandleAsync(ChangePartnerAppearanceCommand command, CancellationToken cancellationToken)
    {
        if (tenant.PartnerPortalId is not { } partner || tenant.CurrentTenantId != partner)
            return Result<TenantBrandingResponse>.Failure(PartnerErrors.PanelNotFound);
        // the answer says it is still the partner's address, or the page would take it for a company's
        return (await change.HandleAsync(command.Look, cancellationToken)).Map(branding => branding with { PartnerPortal = true });
    }
}
