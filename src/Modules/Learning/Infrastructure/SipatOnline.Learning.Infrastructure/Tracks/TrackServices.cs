using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Tracks;

namespace SipatOnline.Learning.Infrastructure.Tracks;

/// <summary>The days a company makes by hand, one by one.</summary>
internal static class TrackServices
{
    public static IServiceCollection AddTracks(this IServiceCollection services)
    {
        services.AddScoped<ITrackStore, EfTrackStore>();
        services.AddScoped<ITrackAssignments, EfTrackAssignments>();
        services.AddScoped<LearningChanges>();
        return services;
    }
}
