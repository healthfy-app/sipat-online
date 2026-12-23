using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Infrastructure.Configuration;

/// <summary>
/// The addresses of the platform and the company it starts with, under <c>SipatOnline:Tenant</c>. A production that starts
/// empty has no first company: its id, key and name are left out together.
/// </summary>
public sealed class TenantRuntimeOptions
{
    public const string SectionName = "SipatOnline:Tenant";

    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Under it each company has its address: <c>sipatonline.com</c>, for <c>empresa.sipatonline.com</c>.</summary>
    public string BaseDomain { get; set; } = string.Empty;

    /// <summary>The operation's own address.</summary>
    public string PlatformHost { get; set; } = string.Empty;

    /// <summary>The first company came whole, or was left out whole.</summary>
    public bool HasFirstCompanyOrNone => Id == Guid.Empty
        ? string.IsNullOrWhiteSpace(Key) && string.IsNullOrWhiteSpace(Name)
        : TenantKey.Create(Key).IsSuccess && !string.IsNullOrWhiteSpace(Name);

    public bool HasBaseDomain => IsAddress(BaseDomain);

    /// <summary>The operation has an address, and it is not the one the companies are under.</summary>
    public bool HasPlatformHost => IsAddress(PlatformHost) && !IsSame(Bare(PlatformHost), BaseDomain);

    public bool IsPlatformHost(string host)
    {
        var asked = Bare(host);
        return IsSame(asked, PlatformHost) || IsSame(asked, BaseDomain);
    }

    /// <summary>What comes before the base domain in an address (<c>empresa</c>); null for an address outside it.</summary>
    public string? SubdomainOf(string host)
    {
        var suffix = $".{Bare(BaseDomain)}";
        var normalized = Bare(host).ToLowerInvariant();
        return normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? normalized[..^suffix.Length] : null;
    }

    private static bool IsAddress(string host) => !string.IsNullOrWhiteSpace(host) && Uri.CheckHostName(Bare(host)) == UriHostNameType.Dns;

    private static bool IsSame(string bare, string host) => string.Equals(bare, Bare(host), StringComparison.OrdinalIgnoreCase);

    private static string Bare(string host) => host.Trim().TrimEnd('.');
}
