using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Infrastructure.GameMetrics;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>The games ranking, and how each game goes.</summary>
internal static class RankingServices
{
    public static IServiceCollection AddGameRanking(this IServiceCollection services)
    {
        services.AddOptions<RankingMemoryOptions>().BindConfiguration(RankingMemoryOptions.SectionName)
            .Validate(options => options.IsValid, $"{RankingMemoryOptions.SectionName}: the time must be positive, and no longer than 10 minutes.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<RankingMemoryOptions>>().Value);
        services.AddSingleton<RankingMemory>();

        services.AddScoped<EfRankingBoards>();
        services.AddScoped<IRankingBoards, RememberedRankingBoards>();
        services.AddScoped<IRankingFaces, EfRankingFaces>();
        services.AddScoped<IRankingSettingsStore, EfRankingSettingsStore>();
        services.AddScoped<RankingReading>();
        services.AddScoped<EfGameMetricsReads>();
        services.AddScoped<IGameMetricsReads, RememberedGameMetrics>();
        return services;
    }
}
