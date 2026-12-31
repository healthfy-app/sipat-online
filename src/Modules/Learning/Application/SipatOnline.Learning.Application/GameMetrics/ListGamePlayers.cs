using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Who finished a game of the company. A game nobody there played, or that does not exist, has nobody.</summary>
public sealed class ListGamePlayers(ITenantContext tenant, IGamePlayers players) : IUseCase<ListGamePlayersQuery, Page<GamePlayer>>
{
    public async Task<Result<Page<GamePlayer>>> HandleAsync(ListGamePlayersQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return LearningErrors.TenantRequired;

        return Result<Page<GamePlayer>>.Success(
            await players.OfGameAsync(company.Value, query.GameId, query.Scope, query.SectorId, query.List, cancellationToken));
    }
}
