using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Application.Quality.Viewers;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>How the videos play for people: what each player reports, and the panel made of it.</summary>
internal static class QualityServices
{
    public static IServiceCollection AddPlaybackQuality(this IServiceCollection services)
    {
        services.AddScoped<IPlaybackQualityStore, EfPlaybackQualityStore>();
        services.AddScoped<IPlaybackQualityDashboardStore, EfPlaybackQualityDashboardStore>();
        services.AddScoped<IWorstPlaybackStore, EfWorstPlaybackStore>();
        services.AddScoped<IQualityViewers, EfQualityViewers>();
        services.AddScoped<WorstPlayback>();
        services.AddScoped<CompanyQualityReading>();
        services.AddSingleton<IPlaybackQualityPdfRenderer, PlaybackQualityPdfRenderer>();
        return services;
    }
}
