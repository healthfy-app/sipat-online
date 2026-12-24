using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Branding;

/// <summary>
/// The look the portal is painted with: the operation's own on its address, the company's on the company's address,
/// and the standard colors for a company whose plan has no look of its own.
/// </summary>
public sealed class GetCompanyBranding(ITenantContext tenantContext, ICompanyBrandingQueries companies)
    : IUseCase<GetCompanyBrandingQuery, TenantBrandingResponse>
{
    private const string PlatformKey = "platform";
    private const string PlatformName = "SIPAT Online";

    private static readonly TenantBrandingResponse PlatformLook = new(
        PlatformKey, PlatformName, null, TenantBranding.Default.PrimaryColor.Value, TenantBranding.Default.SecondaryColor.Value,
        PlatformPortal: true);

    public async Task<Result<TenantBrandingResponse>> HandleAsync(GetCompanyBrandingQuery query, CancellationToken cancellationToken)
    {
        if (query.OnPlatformHost && tenantContext.CurrentTenantId is null) return Result<TenantBrandingResponse>.Success(PlatformLook);
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } companyId)
            return Result<TenantBrandingResponse>.Failure(TenancyErrors.CompanyContextRequired);
        var company = await companies.FindAsync(companyId, cancellationToken);
        if (company is null) return Result<TenantBrandingResponse>.Failure(TenancyErrors.BrandingNotFound);

        var shown = ShownBranding.Of(company);
        // the login banner is a picture apart from the look: only its address goes, when there is one and the plan shows it
        var banner = ShownBranding.IsOwn(company) && company.BannerVersion is { } version ? TenantImageAddress.Banner(company.Key, version) : null;
        // the operator inside a company: the look is the company's, the address is still the operation's
        return Result<TenantBrandingResponse>.Success(new TenantBrandingResponse(company.Key, company.Name, shown.LogoReference,
            shown.PrimaryColor.Value, shown.SecondaryColor.Value, banner, PlatformPortal: query.OnPlatformHost,
            Avatar3d: !company.Avatar3dDisabled, PartnerPortal: company.IsPartner));
    }
}
