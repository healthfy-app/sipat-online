using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Playback;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>What plays for a participant: the library's videos or, in development, public samples.</summary>
internal static class PlaybackServices
{
    public static IServiceCollection AddVideoPlayback(this IServiceCollection services)
    {
        services.AddOptions<PlaybackOptions>().BindConfiguration(PlaybackOptions.SectionName)
            .Validate(options => options.IsKnown, $"Configure {PlaybackOptions.SectionName}:Provider como Development ou Catalog.")
            .Validate<IHostEnvironment>((options, environment) => environment.IsDevelopment() || !options.Is(PlaybackOptions.Development),
                $"{PlaybackOptions.SectionName}:Provider=Development só pode ser usado em desenvolvimento.")
            .Validate(options => options.HasTimes, $"{PlaybackOptions.SectionName}: os tempos precisam ser positivos, e o link dura no máximo 7 dias.")
            // left out, the samples play where their trainings are made
            .PostConfigure<IHostEnvironment, IConfiguration>((options, environment, configuration) =>
            {
                if (!string.IsNullOrEmpty(options.Provider)) return;
                var samples = environment.IsDevelopment() && configuration.GetValue<bool>("SipatOnline:Learning:DevelopmentSampleEnabled");
                options.Provider = samples ? PlaybackOptions.Development : PlaybackOptions.Catalog;
            })
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<PlaybackOptions>>().Value);

        services.AddScoped<IPlayableVideos, EfPlayableVideos>();
        services.AddScoped<IPlaybackGrants, EfPlaybackGrants>();
        services.AddScoped<IRetention, PlaybackRetention>();
        services.AddScoped<PlaybackSources>();
        services.AddScoped<CatalogPlayback>();
        services.AddSingleton<DevelopmentSampleVideoProvider>();
        services.AddScoped<DevelopmentCatalogVideoProvider>();
        services.AddScoped<IVideoPlaybackProvider>(provider => PlaysSamples(provider)
            ? provider.GetRequiredService<DevelopmentCatalogVideoProvider>()
            : provider.GetRequiredService<CatalogPlayback>());
        services.AddScoped<IPlaybackEvidenceVerifier>(provider => PlaysSamples(provider)
            ? provider.GetRequiredService<DevelopmentSampleVideoProvider>()
            : provider.GetRequiredService<CatalogPlayback>());
        return services;
    }

    private static bool PlaysSamples(IServiceProvider provider) => provider.GetRequiredService<PlaybackOptions>().Is(PlaybackOptions.Development);
}
