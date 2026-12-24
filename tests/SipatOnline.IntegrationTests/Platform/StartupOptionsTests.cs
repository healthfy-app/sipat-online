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
    // the mail server and the site are read by their names and by the ones the environments still have
    [InlineData("SipatOnline:Mail:Port", "0", "SipatOnline:Mail")]
    [InlineData("SipatOnline:QuoteMail:Port", "0", "SipatOnline:QuoteMail")]
    [InlineData("SipatOnline:Site:Batch", "0", "SipatOnline:Site")]
    [InlineData("SipatOnline:SiteOrders:Batch", "0", "SipatOnline:SiteOrders")]
    public async Task A_time_that_cannot_be_stops_the_start(string key, string value, string named)
    {
        await using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { [key] = value })));

        var failure = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains(named, failure.ToString(), StringComparison.Ordinal);
    }
}
