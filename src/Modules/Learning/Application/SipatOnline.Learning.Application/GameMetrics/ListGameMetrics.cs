using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How each game went for the company, the most played first.</summary>
public sealed class ListGameMetrics(ITenantContext tenant, IGameMetricsReads metrics) : IUseCase<ListGameMetricsQuery, IReadOnlyList<GameMetric>>
{
    public async Task<Result<IReadOnlyList<GameMetric>>> HandleAsync(ListGameMetricsQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return LearningErrors.TenantRequired;

        var played = await metrics.OfCompanyAsync(company.Value, query.Scope, query.SectorId, cancellationToken);
        return Result<IReadOnlyList<GameMetric>>.Success(
            [.. played.Select(GameMetric.Of).OrderByDescending(game => game.Players).ThenBy(game => game.Title, Portuguese.ByName)]);
    }
}
