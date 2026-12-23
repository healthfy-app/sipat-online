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
        PlatformKey, PlatformName, null, TenantBranding.Default.PrimaryColor.Value, TenantBranding.Default.SecondaryColor.Value, null,
        PlatformPortal: true);

    public async Task<Result<TenantBrandingResponse>> HandleAsync(GetCompanyBrandingQuery query, CancellationToken cancellationToken)
    {
        if (query.OnPlatformHost && tenantContext.CurrentTenantId is null) return Result<TenantBrandingResponse>.Success(PlatformLook);
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } companyId)
            return Result<TenantBrandingResponse>.Failure(TenancyErrors.CompanyContextRequired);
        var company = await companies.FindAsync(companyId, cancellationToken);
        if (company is null) return Result<TenantBrandingResponse>.Failure(TenancyErrors.BrandingNotFound);

        var saved = SavedLook(company);
        // the operator inside a company: the look is the company's, the address is still the operation's
        var look = new TenantBrandingResponse(company.Key, company.Name, saved.LogoReference, saved.PrimaryColor.Value,
            saved.SecondaryColor.Value, saved.CustomDomain, PlatformPortal: query.OnPlatformHost, Avatar3d: !company.Avatar3dDisabled,
            PartnerPortal: company.IsPartner);

        // logo e cores da empresa são do plano Ouro em diante: nos outros planos o portal usa a identidade padrão
        if (Enum.IsDefined(company.Plan) && !CompanyCapabilities.For(company.Plan).CustomBranding)
        {
            return Result<TenantBrandingResponse>.Success(look with
            {
                LogoReference = null,
                PrimaryColor = TenantBranding.Default.PrimaryColor.Value,
                SecondaryColor = TenantBranding.Default.SecondaryColor.Value,
                BannerReference = null
            });
        }

        // o banner de entrada fica fora do domínio: só informamos o endereço quando existe
        return Result<TenantBrandingResponse>.Success(company.BannerVersion is { } version
            ? look with { BannerReference = TenantImageAddress.Banner(company.Key, version) }
            : look);
    }

    private static TenantBranding SavedLook(CompanyBrandingView company)
    {
        var branding = TenantBranding.Reconstitute(company.LogoReference, company.PrimaryColor, company.SecondaryColor, company.CustomDomain);
        return branding.IsSuccess
            ? branding.Value
            : throw new InvalidOperationException($"Tenant {company.Id:D} has invalid persisted branding: {branding.Error.Code}.");
    }
}
