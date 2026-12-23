using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace SipatOnline.Api.Hosting.Proxies;

/// <summary>
/// From whom the API takes the address and the scheme of a request. Asked only when the API starts to serve, so what runs
/// once from the command line needs no proxy configured.
/// </summary>
internal sealed class TrustedProxies(
    IHostEnvironment environment,
    IOptions<KnownProxyOptions> known,
    IOptions<DevelopmentProxyOptions> development,
    ILogger<TrustedProxies> logger) : IConfigureOptions<ForwardedHeadersOptions>
{
    public void Configure(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        if (environment.IsDevelopment())
        {
            TrustTheLocalOnes(options, development.Value);
        }
        else
        {
            TrustTheConfigured(options, known.Value);
        }
    }

    private void TrustTheLocalOnes(ForwardedHeadersOptions options, DevelopmentProxyOptions proxy)
    {
        try
        {
            foreach (var address in Dns.GetHostAddresses(proxy.Host)) options.KnownProxies.Add(address);
        }
        catch (SocketException exception)
        {
            logger.LogWarning(
                "Development proxy host {Host} could not be resolved ({Error}); trusting the private networks",
                proxy.Host,
                exception.Message);
        }

        foreach (var network in proxy.PrivateNetworks) options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }

    private static void TrustTheConfigured(ForwardedHeadersOptions options, KnownProxyOptions proxies)
    {
        var networks = proxies.KnownNetworks.Where(network => !string.IsNullOrWhiteSpace(network)).ToArray();
        if (proxies.KnownProxies.Length == 0 && networks.Length == 0)
        {
            throw new InvalidOperationException(
                "Configure SipatOnline:ForwardedHeaders:KnownProxies or SipatOnline:ForwardedHeaders:KnownNetworks " +
                "with at least one trusted forwarded-header proxy outside Development.");
        }

        foreach (var network in networks)
        {
            if (!System.Net.IPNetwork.TryParse(network, out var trusted))
            {
                throw new InvalidOperationException(
                    $"The trusted forwarded-header network '{network}' is not a valid CIDR range.");
            }

            options.KnownIPNetworks.Add(trusted);
        }

        foreach (var address in proxies.KnownProxies)
        {
            if (!IPAddress.TryParse(address, out var trusted))
            {
                throw new InvalidOperationException(
                    $"The trusted forwarded-header proxy address '{address}' is not a valid IP address.");
            }

            options.KnownProxies.Add(trusted);
        }
    }
}
