using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>The look of a company: its two colors, and its logo, which is always a picture kept by the portal.</summary>
public sealed partial record TenantBranding
{
    public const string DefaultPrimaryColor = "#1F2937";
    public const string DefaultSecondaryColor = "#FFFFFF";

    private TenantBranding(string? logoReference, BrandColor primaryColor, BrandColor secondaryColor)
    {
        LogoReference = logoReference;
        PrimaryColor = primaryColor;
        SecondaryColor = secondaryColor;
    }

    public string? LogoReference { get; }

    public BrandColor PrimaryColor { get; }

    public BrandColor SecondaryColor { get; }

    public static TenantBranding Default { get; } = Create(null, DefaultPrimaryColor, DefaultSecondaryColor).Value;

    public static Result<TenantBranding> Create(string? logoReference, string? primaryColor, string? secondaryColor)
    {
        if (logoReference is not null && OwnLogo(logoReference) is null) return TenantErrors.LogoReferenceInvalid;
        var primary = BrandColor.Create(primaryColor);
        if (!primary.IsSuccess) return primary.Error;
        var secondary = BrandColor.Create(secondaryColor);
        if (!secondary.IsSuccess) return secondary.Error;
        return Result<TenantBranding>.Success(new TenantBranding(logoReference, primary.Value, secondary.Value));
    }

    /// <summary>The look as it was kept. A logo kept as an address of another site, as it once could be, reads as none.</summary>
    public static Result<TenantBranding> Reconstitute(string? logoReference, string? primaryColor, string? secondaryColor) =>
        Create(OwnLogo(logoReference), primaryColor, secondaryColor);

    /// <summary>The address of a logo when it is of a picture kept by the portal; any other is none.</summary>
    public static string? OwnLogo(string? logoReference) =>
        logoReference is not null && LogoAddress().IsMatch(logoReference) ? logoReference : null;

    [GeneratedRegex(@"^/api/tenant/logo/[a-z0-9-]+\?v=[a-f0-9]{16}\z", RegexOptions.CultureInvariant)]
    private static partial Regex LogoAddress();
}
