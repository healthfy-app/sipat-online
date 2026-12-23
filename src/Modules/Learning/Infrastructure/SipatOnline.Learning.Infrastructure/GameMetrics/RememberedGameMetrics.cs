using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Infrastructure.Ranking;

namespace SipatOnline.Learning.Infrastructure.GameMetrics;

/// <summary>How the games go, kept for a few seconds as the ranking is.</summary>
public sealed class RememberedGameMetrics(EfGameMetricsReads metrics, RankingMemory memory) : IGameMetricsReads
{
    public Task<IReadOnlyList<PlayedGame>> OfCompanyAsync(Guid companyId, PeopleScope scope, Guid? sectorId, CancellationToken cancellationToken) =>
        memory.KeptAsync($"game-metrics:{companyId:N}:{scope.Key}:{sectorId:N}", token => metrics.OfCompanyAsync(companyId, scope, sectorId, token), cancellationToken);

    public Task<IReadOnlyList<LibraryGameMetric>> OfLibraryAsync(CancellationToken cancellationToken) =>
        memory.KeptAsync("game-library-metrics", metrics.OfLibraryAsync, cancellationToken);
}
