using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Branding;

/// <summary>
/// The look people see of a company: the one it saved, where its plan has a look of its own, and the standard one where it
/// does not. What was saved stays saved, and shows again when the plan has it.
/// </summary>
public static class ShownBranding
{
    public static TenantBranding Of(CompanyBrandingView company)
    {
        var saved = TenantBranding.Reconstitute(company.LogoReference, company.PrimaryColor, company.SecondaryColor);
        if (!saved.IsSuccess) throw new InvalidOperationException($"Tenant {company.Id:D} has invalid persisted branding: {saved.Error.Code}.");
        return IsOwn(company) ? saved.Value : TenantBranding.Default;
    }

    public static bool IsOwn(CompanyBrandingView company) => CompanyCapabilities.For(company.Plan).CustomBranding;
}
