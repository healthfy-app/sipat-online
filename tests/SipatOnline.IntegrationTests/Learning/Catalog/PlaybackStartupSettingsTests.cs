using Microsoft.AspNetCore.Hosting;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// A wrong storage or playback setting stops the server as it starts.
/// </summary>
public sealed class PlaybackStartupSettingsTests
{
    [Fact]
    public void Startup_fails_when_an_r2_field_is_missing()
    {
        using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:VideoStorage:Provider", "R2");
            builder.UseSetting("SipatOnline:VideoStorage:R2:ServiceUrl", "https://account.r2.cloudflarestorage.com");
            builder.UseSetting("SipatOnline:VideoStorage:R2:AccessKeyId", "key");
            builder.UseSetting("SipatOnline:VideoStorage:R2:SecretAccessKey", "secret");
        });

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("Configure SipatOnline:VideoStorage:R2:Bucket.", error.ToString());
    }

    [Fact]
    public void Startup_fails_on_an_unknown_storage_provider()
    {
        using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
            builder.UseSetting("SipatOnline:VideoStorage:Provider", "Cloudflare"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("Configure SipatOnline:VideoStorage:Provider como File ou R2.", error.ToString());
    }

    [Fact]
    public void Startup_fails_when_the_development_playback_provider_runs_outside_development()
    {
        using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("SipatOnline:Learning:Playback:Provider", "Development");
        });

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(
            "SipatOnline:Learning:Playback:Provider=Development só pode ser usado em desenvolvimento.",
            error.ToString());
    }

    [Fact]
    public void Startup_fails_on_an_unknown_playback_provider()
    {
        using var factory = new SipatOnlineApiFactory().WithWebHostBuilder(builder =>
            builder.UseSetting("SipatOnline:Learning:Playback:Provider", "Cloudflare"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("Configure SipatOnline:Learning:Playback:Provider como Development ou Catalog.", error.ToString());
    }
}
