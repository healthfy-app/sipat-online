using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace SipatOnline.IntegrationTests;

/// <summary>The Tenancy settings are checked when the host starts: a wrong value stops it and names its key. Needs no database.</summary>
public sealed class TenancyOptionsTests
{
    [Fact]
    public async Task Host_cache_lifetime_must_be_positive()
    {
        await using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["SipatOnline:Tenancy:HostCacheLifetime"] = "00:00:00" })));

        var failure = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains("SipatOnline:Tenancy:HostCacheLifetime", failure.ToString(), StringComparison.Ordinal);
    }
}
