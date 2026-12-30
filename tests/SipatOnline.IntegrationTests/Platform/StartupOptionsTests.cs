using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>The settings are checked when the host starts: a wrong value stops it and names its key. Needs no database.</summary>
public sealed class StartupOptionsTests
{
    [Theory]
    [InlineData("SipatOnline:Tenancy:HostCacheLifetime", "00:00:00", "SipatOnline:Tenancy:HostCacheLifetime")]
    // a session that lasts nothing would refuse everything anyone watches
    [InlineData("SipatOnline:Learning:Playback:SessionLifetime", "00:00:00", "SipatOnline:Learning:Playback")]
    [InlineData("SipatOnline:RankingMemory:Kept", "00:00:00", "SipatOnline:RankingMemory")]
    [InlineData("Retention:Every", "00:00:00", "Retention")]
    [InlineData("SipatOnline:Mail:Port", "0", "SipatOnline:Mail")]
    [InlineData("SipatOnline:Site:Batch", "0", "SipatOnline:Site")]
    public async Task A_time_that_cannot_be_stops_the_start(string key, string value, string named)
    {
        var refused = new RefusedOptions();
        await using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { [key] = value }));
            builder.ConfigureTestServices(refused.Attach);
        });

        Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.NotNull(refused.Refusal);
        Assert.Contains(named, refused.Refusal.ToString(), StringComparison.Ordinal);
    }
}
