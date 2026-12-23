namespace SipatOnline.Api.Hosting.Proxies;

/// <summary>The proxy in front of the API in Development, under <c>SipatOnline:DevelopmentProxy</c>.</summary>
public sealed class DevelopmentProxyOptions
{
    public const string SectionName = "SipatOnline:DevelopmentProxy";

    public string Host { get; set; } = "localhost";

    /// <summary>
    /// The private networks a local Docker uses. In Docker the proxy is the web container: stopped, its name does not
    /// resolve, and restarted it may come back with another address; trusting these (Development only), the API starts and
    /// keeps working whichever order the containers come up in.
    /// </summary>
    public string[] PrivateNetworks { get; } = ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"];
}
