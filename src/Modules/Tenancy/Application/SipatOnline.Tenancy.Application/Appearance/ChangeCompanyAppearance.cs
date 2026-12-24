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
        if (tenantContext.CurrentTenantId is not { } companyId || string.IsNullOrWhiteSpace(actor.UserId)) return AppearanceErrors.Forbidden;
        var pictures = AppearanceUpload.Read(command, logos);
        if (!pictures.IsSuccess) return pictures.Error;
        if (await companies.FindAsync(companyId.Value, cancellationToken) is not { } company) return AppearanceErrors.NotFound;

        var (logo, banner, bannerContentType) = pictures.Value;
        var branding = TenantBranding.Create(LogoAfter(command, logo, company), command.PrimaryColor, command.SecondaryColor);
        if (!branding.IsSuccess) return branding.Error;

        var look = branding.Value;
        await audited.RunAsync(
            async token =>
            {
                await companies.SaveAsync(new CompanyAppearanceChange(company.Id, look.LogoReference, look.PrimaryColor.Value, look.SecondaryColor.Value,
                    command.RemoveLogo || logo is not null, logo, command.RemoveBanner || banner is not null, banner, bannerContentType), token);
                return Done.Success;
            },
            _ => lines.In(companyId, CompanyAuditActions.AppearanceUpdated, CompanyAuditActions.Subject, company.Id), cancellationToken);

        return Result<TenantBrandingResponse>.Success(new TenantBrandingResponse(company.Key, company.Name, look.LogoReference,
            look.PrimaryColor.Value, look.SecondaryColor.Value, BannerAfter(command, banner, company), Avatar3d: !company.Avatar3dDisabled));
    }

    /// <summary>The address of the logo once this is saved: none, the one it has or the one of the picture that came.</summary>
    private static string? LogoAfter(ChangeCompanyAppearanceCommand command, byte[]? sent, CompanyAppearance company) =>
        command.RemoveLogo ? null
        : sent is null ? TenantBranding.OwnLogo(company.LogoReference)
        : TenantImageAddress.Logo(company.Key, TenantImageAddress.VersionOf(sent));

    private static string? BannerAfter(ChangeCompanyAppearanceCommand command, byte[]? sent, CompanyAppearance company)
    {
        if (command.RemoveBanner) return null;
        var version = sent is null ? company.BannerVersion : TenantImageAddress.VersionOf(sent);
        return version is null ? null : TenantImageAddress.Banner(company.Key, version);
    }
}
