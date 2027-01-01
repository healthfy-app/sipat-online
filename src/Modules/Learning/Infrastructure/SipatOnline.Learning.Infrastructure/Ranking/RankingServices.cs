using Microsoft.Extensions.Caching.Memory;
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
            .Validate(options => options.IsValid, $"{RankingMemoryOptions.SectionName}: the time must be from a millisecond to 10 minutes.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<RankingMemoryOptions>>().Value);
        // a memory of its own: adding up a big company holds nobody who is watching a draw, nor the other way round
        services.AddSingleton(provider => new RankingMemory(
            new ShortMemory(provider.GetRequiredService<IMemoryCache>()), provider.GetRequiredService<RankingMemoryOptions>()));

        services.AddScoped<EfRankingBoards>();
        services.AddScoped<IRankingBoards, RememberedRankingBoards>();
        services.AddScoped<IRankingFaces, EfRankingFaces>();
        services.AddScoped<IRankingSettingsStore, EfRankingSettingsStore>();
        services.AddScoped<RankingReading>();
        services.AddScoped<EfGameMetricsReads>();
        services.AddScoped<IGameMetricsReads, RememberedGameMetrics>();
        services.AddScoped<IGamePlayers, EfGamePlayers>();
        return services;
    }
}
