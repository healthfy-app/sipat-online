namespace SipatOnline.Api.Hosting.Proxies;

/// <summary>Whom the API believes about who is asking (<see cref="TrustedProxies"/>), with its settings.</summary>
internal static class ProxyServices
{
    public static IServiceCollection AddTrustedProxies(this IServiceCollection services)
    {
        services.AddOptions<KnownProxyOptions>().BindConfiguration(KnownProxyOptions.SectionName);
        services.AddOptions<DevelopmentProxyOptions>().BindConfiguration(DevelopmentProxyOptions.SectionName);
        return services.ConfigureOptions<TrustedProxies>();
    }
}
