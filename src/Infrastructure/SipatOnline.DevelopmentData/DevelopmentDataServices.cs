using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SipatOnline.DevelopmentData.Demo;
using SipatOnline.DevelopmentData.LearningSample;
using SipatOnline.DevelopmentData.Videos;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.DevelopmentData;

/// <summary>
/// What only a development machine has: accounts, companies and trainings to look at, and the public videos they play. The
/// host adds it in development and nowhere else, after the modules: it takes the place of their playback, and what it puts
/// in the database comes after what they start with.
/// </summary>
public static class DevelopmentDataServices
{
    public static IServiceCollection AddDevelopmentData(this IServiceCollection services)
    {
        services.AddOptions<SampleParticipantOptions>().BindConfiguration(SampleParticipantOptions.SectionName)
            .Validate(options => options.IsLeftOut || options.IsComplete,
                "Development learning participant login, display name, and password must be configured together.")
            .ValidateOnStart();
        services.AddOptions<LearningSampleOptions>().BindConfiguration(LearningSampleOptions.SectionName);
        services.AddOptions<DemoPresentationOptions>().BindConfiguration(DemoPresentationOptions.SectionName)
            .Validate(options => options.IsValid,
                $"{DemoPresentationOptions.SectionName}:{nameof(DemoPresentationOptions.VideoSizeBytes)} must be the size of the shared demo video, greater than zero.")
            .ValidateOnStart();
        services.AddSettings<SampleParticipantOptions>();
        services.AddSettings<LearningSampleOptions>();
        services.AddSettings<DemoPresentationOptions>();
        services.AddScoped<DevelopmentParticipants>();
        services.AddScoped<DevelopmentTrainings>();
        services.AddSampleVideos();
        services.AddLearningSample();
        services.AddDemoPresentation();
        return services;
    }

    private static void AddSampleVideos(this IServiceCollection services)
    {
        services.AddOptions<SampleVideosOptions>().BindConfiguration(SampleVideosOptions.SectionName)
            .Validate(options => options.IsValid, $"{SampleVideosOptions.SectionName}: each video needs an address and a length, and a session a positive time.")
            .ValidateOnStart();
        services.AddSettings<SampleVideosOptions>();
        // left out, the samples play where their trainings are made
        services.AddOptions<PlaybackOptions>().Configure<IOptions<LearningSampleOptions>>((playback, sample) =>
        {
            if (string.IsNullOrEmpty(playback.Provider) && sample.Value.DevelopmentSampleEnabled) playback.Provider = PlaybackOptions.Development;
        });

        services.AddSingleton<PublicSampleVideos>();
        services.Replace(ServiceDescriptor.Singleton<ISampleVideos>(provider => provider.GetRequiredService<PublicSampleVideos>()));
        services.AddSingleton<DevelopmentSampleVideoProvider>();
        services.AddScoped<DevelopmentCatalogVideoProvider>();
        services.Replace(ServiceDescriptor.Scoped<IVideoPlaybackProvider>(provider => PlaysSamples(provider)
            ? provider.GetRequiredService<DevelopmentCatalogVideoProvider>()
            : provider.GetRequiredService<CatalogPlayback>()));
        services.Replace(ServiceDescriptor.Scoped<IPlaybackEvidenceVerifier>(provider => PlaysSamples(provider)
            ? provider.GetRequiredService<DevelopmentSampleVideoProvider>()
            : provider.GetRequiredService<CatalogPlayback>()));
    }

    private static void AddLearningSample(this IServiceCollection services)
    {
        services.AddScoped<SampleParticipant>();
        services.AddScoped<SampleTraining>();
        services.AddScoped<IDatabaseSeed, LearningSampleSeed>();
    }

    private static void AddDemoPresentation(this IServiceCollection services)
    {
        services.AddScoped<DemoCompanies>();
        services.AddScoped<DemoLibrary>();
        services.AddScoped<DemoTrainings>();
        services.AddScoped<IDatabaseSeed, DemoPresentationSeed>();
        // the games go in the trainings the presentation made
        services.AddScoped<DemoActivities>();
        services.AddScoped<IDatabaseSeed, DemoGamesSeed>();
    }

    private static void AddSettings<TOptions>(this IServiceCollection services) where TOptions : class =>
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<TOptions>>().Value);

    private static bool PlaysSamples(IServiceProvider provider) => provider.GetRequiredService<PlaybackOptions>().Is(PlaybackOptions.Development);
}
