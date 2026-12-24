namespace SipatOnline.Api.Hosting.Proxies;

/// <summary>
/// The proxies whose word is taken for who is asking, outside Development, under <c>SipatOnline:ForwardedHeaders</c>:
/// single addresses (the VM's nginx) or whole networks (a container reachable only through its proxy). At least one is
/// needed; <see cref="TrustedProxies"/> refuses to start without it, and only when the API starts to serve.
/// </summary>
public sealed class KnownProxyOptions
{
    public const string SectionName = "SipatOnline:ForwardedHeaders";

    public string[] KnownProxies { get; set; } = [];

    /// <summary>In CIDR (Cloudflare Containers: 0.0.0.0/0 and ::/0). A blank one is the same as none.</summary>
    public string[] KnownNetworks { get; set; } = [];
}
