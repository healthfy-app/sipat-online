using System.Security.Cryptography;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>
/// The public address of a company's logo and of its entry banner. The version at the end is the hash of the picture, so a
/// new picture comes with a new address and a browser may keep each one for good.
/// </summary>
public static class TenantImageAddress
{
    /// <summary>How much of the hash tells one picture from another. The database works out the banner's in the same way.</summary>
    public const int VersionLength = 16;

    public static string Logo(string companyKey, string version) => LogoAddress.Of(companyKey, version);

    public static string Banner(string companyKey, string version) => $"/api/tenant/banner/{companyKey}?v={version}";

    public static string VersionOf(byte[] picture) => Convert.ToHexStringLower(SHA256.HashData(picture))[..VersionLength];
}
