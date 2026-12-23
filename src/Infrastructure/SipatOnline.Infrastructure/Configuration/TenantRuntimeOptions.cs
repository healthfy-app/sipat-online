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

    public bool IsPlatformHost(string host)
    {
        var normalized = host.Trim().TrimEnd('.');
        return string.Equals(normalized, PlatformHost.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, BaseDomain.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>What comes before the base domain in an address (<c>empresa</c>); null for an address outside it.</summary>
    public string? SubdomainOf(string host)
    {
        var suffix = $".{BaseDomain.Trim().TrimEnd('.')}";
        var normalized = host.Trim().TrimEnd('.').ToLowerInvariant();
        return normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? normalized[..^suffix.Length] : null;
    }
}
