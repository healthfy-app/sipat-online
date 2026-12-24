using System.Text.RegularExpressions;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>The address the portal gives a logo it keeps: the company's, and the version of the picture.</summary>
public static partial class LogoAddress
{
    public static string Of(string companyKey, string version) => $"/api/tenant/logo/{companyKey}?v={version}";

    /// <summary>Whether an address is of a logo kept by the portal; one of another site, or none, is not.</summary>
    public static bool IsOurs(string? address) => address is not null && Kept().IsMatch(address);

    [GeneratedRegex(@"^/api/tenant/logo/[a-z0-9-]+\?v=[a-f0-9]{16}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Kept();
}
