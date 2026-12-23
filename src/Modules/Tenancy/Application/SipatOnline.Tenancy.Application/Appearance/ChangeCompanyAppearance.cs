using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>
/// The company's administrator changes its look: the two colors, and the logo and the entry banner, sent or removed.
/// Every picture is checked before anything is saved, and the change is saved together with its audit.
/// </summary>
public sealed class ChangeCompanyAppearance(
    ITenantContext tenantContext,
    ICurrentActor actor,
    ICompanyAppearanceStore companies,
    ILogoValidator logos,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse>
{
    public async Task<Result<TenantBrandingResponse>> HandleAsync(ChangeCompanyAppearanceCommand command, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { } companyId || string.IsNullOrWhiteSpace(actor.UserId))
            return Result<TenantBrandingResponse>.Failure(AppearanceErrors.Forbidden);
        if (command.RemoveLogo && command.LogoBase64 is not null)
            return Result<TenantBrandingResponse>.Failure(AppearanceErrors.LogoOrRemove);
        if (AppearanceUpload.ReadLogo(command.LogoBase64, logos, out var logo) is { } logoRefusal)
            return Result<TenantBrandingResponse>.Failure(logoRefusal);
        if (command.RemoveBanner && command.BannerBase64 is not null)
            return Result<TenantBrandingResponse>.Failure(AppearanceErrors.BannerOrRemove);
        if (AppearanceUpload.ReadBanner(command.BannerBase64, out var banner, out var bannerContentType) is { } bannerRefusal)
            return Result<TenantBrandingResponse>.Failure(bannerRefusal);

        var company = await companies.FindAsync(companyId.Value, cancellationToken);
        if (company is null) return Result<TenantBrandingResponse>.Failure(AppearanceErrors.NotFound);
        var logoReference = command.RemoveLogo ? null : logo is null ? company.LogoReference : LogoAddress(company.Key, logo);
        var branding = TenantBranding.Create(logoReference, command.PrimaryColor, command.SecondaryColor, company.CustomDomain);
        if (!branding.IsSuccess) return Result<TenantBrandingResponse>.Failure(branding.Error);

        var look = branding.Value;
        await audited.RunAsync(
            async token =>
            {
                await companies.SaveAsync(new CompanyAppearanceChange(company.Id, look.LogoReference, look.PrimaryColor.Value, look.SecondaryColor.Value,
                    command.RemoveLogo || logo is not null, logo, command.RemoveBanner || banner is not null, banner, bannerContentType), token);
                return Done.Success;
            },
            _ => lines.In(companyId, CompanyAuditActions.AppearanceUpdated, CompanyAuditActions.Subject, company.Id), cancellationToken);

        var bannerLength = command.RemoveBanner ? null : banner?.Length ?? company.BannerLength;
        return Result<TenantBrandingResponse>.Success(new TenantBrandingResponse(company.Key, company.Name, look.LogoReference,
            look.PrimaryColor.Value, look.SecondaryColor.Value, company.CustomDomain,
            bannerLength is { } length ? TenantBannerReference.For(company.Key, length) : null,
            Avatar3d: !company.Avatar3dDisabled));
    }

    // the version is the hash of the picture: a new logo comes with a new address
    private static string LogoAddress(string companyKey, byte[] logo) =>
        $"/api/tenant/logo/{companyKey}?v={Convert.ToHexString(SHA256.HashData(logo)).ToLowerInvariant()[..16]}";
}
