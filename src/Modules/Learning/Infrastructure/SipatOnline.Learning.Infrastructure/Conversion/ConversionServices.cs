using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The conversion of the uploads. The worker runs only where it is on (see <see cref="VideoConversionOptions.RunInBackground"/>).</summary>
internal static class ConversionServices
{
    public static IServiceCollection AddVideoConversion(this IServiceCollection services, IConfiguration configuration)
    {
        const string section = VideoConversionOptions.SectionName;
        services.AddOptions<VideoConversionOptions>().BindConfiguration(section)
            .Validate(options => options.HasWorkPath, $"Configure {section}:WorkPath.")
            .Validate(options => options.RenewsInTime, $"{section}:LeaseRenewInterval must be positive and shorter than LeaseDuration.")
            .Validate(options => options.HasTimes, $"{section}: every time must be positive.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<VideoConversionOptions>>().Value);
        services.AddSingleton(provider => provider.GetRequiredService<VideoConversionOptions>().Settings);

        services.AddSingleton<VideoConversionSignal>();
        services.AddSingleton<VideoConversionInstance>();
        services.AddSingleton<VideoConversionActivity>();
        services.AddSingleton<TriedTonight>();
        services.AddSingleton<FfmpegVideoTranscoder>();
        services.AddSingleton<FfmpegProbe>();
        services.AddSingleton<FfmpegSound>();
        services.AddSingleton<ConversionLog>();
        services.AddSingleton<IConversionLog>(provider => provider.GetRequiredService<ConversionLog>());
        services.AddSingleton<IConversionRunLog>(provider => provider.GetRequiredService<ConversionLog>());
        services.AddSingleton<ILeaseLog>(provider => provider.GetRequiredService<ConversionLog>());
        services.AddSingleton<ILeaseRenewal, EfLeaseRenewal>();
        services.AddSingleton<ConversionLeases>();

        services.AddScoped<IVideoConversionQueue, UploadedVideoConversion>();
        services.AddScoped<IConversionJobs, EfConversionJobs>();
        services.AddScoped<IConvertedVideos, EfConvertedVideos>();
        services.AddScoped<IConversionBench, ConversionBench>();
        services.AddScoped<ConversionSources>();
        services.AddScoped<ConversionFailure>();
        services.AddScoped<ConversionResults>();
        services.AddScoped<ConversionQueue>();
        services.AddScoped<ConversionRun>();
        services.AddScoped<VideoConversionProcessor>();
        services.AddScoped<ConversionTurn>();
        if (configuration.GetSection(section).Get<VideoConversionOptions>() is { Enabled: true, RunInBackground: true })
        {
            // One worker per instance, one conversion at a time; instances share the queue through leases.
            services.AddHostedService<VideoConversionWorker>();
        }

        return services;
    }
}
