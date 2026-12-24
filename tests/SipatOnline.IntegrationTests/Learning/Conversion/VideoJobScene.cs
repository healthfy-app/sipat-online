using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// Conversion jobs put in the database by hand, the workers that claim them and the steps that their tests share.
/// </summary>
public abstract class VideoJobScene : IDisposable
{
    protected readonly string root = Path.Combine(Path.GetTempPath(), $"sipat-lease-{Guid.NewGuid():N}");

    protected string WorkPath => Path.Combine(root, "work");

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    protected static async Task<List<VideoConversionJobEntity>> Jobs(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs.AsNoTracking().ToListAsync();
    }

    protected static async Task TakeOver(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs
            .ExecuteUpdateAsync(update => update.SetProperty(job => job.LeasedBy, "other"));
    }

    protected static async Task<bool> ConvertNext(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().ProcessNextAsync(CancellationToken.None);
    }

    protected async Task<WebApplicationFactory<Program>> StartFactory(
        string connectionString, string? leaseDuration = null, string? leaseRenewInterval = null)
    {
        var factory = new SipatOnlineApiFactory(connectionString).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:PlatformCatalog:StoragePath", Path.Combine(root, "storage"));
            builder.UseSetting("SipatOnline:VideoConversion:Enabled", "true");
            builder.UseSetting("SipatOnline:VideoConversion:WorkPath", WorkPath);
            builder.UseSetting("SipatOnline:VideoConversion:RunInBackground", "false");
            if (leaseDuration is not null)
            {
                builder.UseSetting("SipatOnline:VideoConversion:LeaseDuration", leaseDuration);
            }

            if (leaseRenewInterval is not null)
            {
                builder.UseSetting("SipatOnline:VideoConversion:LeaseRenewInterval", leaseRenewInterval);
            }
        });
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        return factory;
    }
}
