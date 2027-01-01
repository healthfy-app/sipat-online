using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Draws.Live;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Draws.Urns;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws: made by hand or set ahead in the days of a training, and watched live.</summary>
internal static class DrawServices
{
    public static IServiceCollection AddDraws(this IServiceCollection services)
    {
        services.AddScoped<EfDrawStore>();
        services.AddScoped<IDrawStore>(provider => provider.GetRequiredService<EfDrawStore>());
        services.AddScoped<IScheduledDrawStore>(provider => provider.GetRequiredService<EfDrawStore>());
        services.AddScoped<IDrawOutlines, EfDrawOutlines>();
        services.AddScoped<IDrawDirectory, EfDrawDirectory>();
        services.AddScoped<DrawAccess>();
        services.AddScoped<DrawUrn>();
        services.AddScoped<UrnAheadReading>();
        services.AddScoped<DrawReading>();
        services.AddScoped<CompanyDrawsReading>();
        services.AddScoped<DrawSchedule>();
        services.AddScoped<DrawLiveReading>();
        services.AddScoped<ScheduledDrawRunner>();
        services.AddHostedService<ScheduledDrawWorker>();
        return services;
    }
}
