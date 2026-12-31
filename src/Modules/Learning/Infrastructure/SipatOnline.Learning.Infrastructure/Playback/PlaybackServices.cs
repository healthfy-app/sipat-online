using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>What plays for a participant: the library's videos. A development machine may put public samples in their place.</summary>
internal static class PlaybackServices
{
    public static IServiceCollection AddVideoPlayback(this IServiceCollection services)
    {
        services.AddOptions<PlaybackOptions>().BindConfiguration(PlaybackOptions.SectionName)
            .Validate(options => options.IsKnown, PlaybackOptions.UnknownProvider)
            .Validate<IHostEnvironment>((options, environment) => environment.IsDevelopment() || !options.Is(PlaybackOptions.Development),
                PlaybackOptions.DevelopmentOnly)
            .Validate(options => options.HasTimes, PlaybackOptions.WrongTimes)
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
        services.AddScoped<CatalogMedia>();
        services.AddScoped<IVideoMediaProvider>(provider => provider.GetRequiredService<CatalogMedia>());
        services.AddScoped<ParticipantPlayback>();
        services.AddScoped<IVideoPlaybackProvider>(provider => provider.GetRequiredService<ParticipantPlayback>());
        services.AddScoped<IPlaybackEvidenceVerifier>(provider => provider.GetRequiredService<ParticipantPlayback>());
        services.AddSingleton<ISampleVideos, NoSampleVideos>();
        return services;
    }
}
