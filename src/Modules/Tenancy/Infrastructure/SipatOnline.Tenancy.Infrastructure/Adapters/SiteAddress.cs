using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>Where the public site answers. Without an address of its own, at the base domain itself (deploy/scripts/deploy-vm.sh).</summary>
public sealed class SiteAddress(IOptions<SiteMailOptions> site, IOptions<TenantRuntimeOptions> tenant)
{
    /// <summary>As https://sipatonline.com, without a bar at the end.</summary>
    public string Value => (string.IsNullOrWhiteSpace(site.Value.SiteUrl)
        ? PortalAddresses.Address(tenant.Value.BaseDomain.Trim().TrimEnd('.').ToLowerInvariant())
        : site.Value.SiteUrl.Trim()).TrimEnd('/');

    /// <summary>The scheme and the host alone, with the port when it is not the usual one: how a gateway asks for the address of the store.</summary>
    public string Origin => Uri.TryCreate(Value, UriKind.Absolute, out var address) ? address.GetLeftPart(UriPartial.Authority) : Value;
}
