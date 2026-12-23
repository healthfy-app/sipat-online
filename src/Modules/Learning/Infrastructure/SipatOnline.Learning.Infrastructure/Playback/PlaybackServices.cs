using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>What plays for a participant: the library's videos. A development machine may put public samples in their place.</summary>
internal static class PlaybackServices
{
    public static IServiceCollection AddVideoPlayback(this IServiceCollection services)
    {
        services.AddOptions<PlaybackOptions>().BindConfiguration(PlaybackOptions.SectionName)
            .Validate(options => options.IsKnown, $"Configure {PlaybackOptions.SectionName}:Provider como Development ou Catalog.")
            .Validate<IHostEnvironment>((options, environment) => environment.IsDevelopment() || !options.Is(PlaybackOptions.Development),
                $"{PlaybackOptions.SectionName}:Provider=Development só pode ser usado em desenvolvimento.")
            .Validate(options => options.HasTimes, $"{PlaybackOptions.SectionName}: os tempos precisam ser positivos, e o link dura no máximo 7 dias.")
            .PostConfigure(options =>
            {
                if (string.IsNullOrEmpty(options.Provider)) options.Provider = PlaybackOptions.Catalog;
            })
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<PlaybackOptions>>().Value);

        services.AddScoped<IPlayableVideos, EfPlayableVideos>();
        services.AddScoped<IPlaybackGrants, EfPlaybackGrants>();
        services.AddScoped<IRetention, PlaybackRetention>();
        services.AddScoped<PlaybackSources>();
        services.AddScoped<CatalogPlayback>();
        services.AddScoped<IVideoPlaybackProvider>(provider => provider.GetRequiredService<CatalogPlayback>());
        services.AddScoped<IPlaybackEvidenceVerifier>(provider => provider.GetRequiredService<CatalogPlayback>());
        services.AddSingleton<ISampleVideos, NoSampleVideos>();
        return services;
    }
}
