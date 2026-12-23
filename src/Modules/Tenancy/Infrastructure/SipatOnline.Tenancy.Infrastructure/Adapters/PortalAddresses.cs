using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The addresses of the portals in this environment: each company's is its key before the base domain.</summary>
public sealed class PortalAddresses(IOptions<TenantRuntimeOptions> options) : IPortalAddresses
{
    /// <summary>Where the operation answers in every environment (deploy/scripts/deploy-vm.sh), refused even where no platform host is set.</summary>
    private const string OperationKey = "ops";

    public string Operation => Address(Host(OperationKey));

    public string Of(string key) => Address(Host(key));

    public bool IsOperation(string key) =>
        string.Equals(key, OperationKey, StringComparison.OrdinalIgnoreCase) || options.Value.IsPlatformHost(Host(key));

    /// <summary>A host as an address: the portals and the site only answer over HTTPS.</summary>
    public static string Address(string host) => $"{Uri.UriSchemeHttps}{Uri.SchemeDelimiter}{host}";

    private string Host(string key) => $"{key.Trim().ToLowerInvariant()}.{options.Value.BaseDomain.Trim().TrimEnd('.').ToLowerInvariant()}";
}
