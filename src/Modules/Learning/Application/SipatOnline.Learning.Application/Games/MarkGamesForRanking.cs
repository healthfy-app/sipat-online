using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Marks many games at once as counting for the ranking, or not: the library has hundreds of them. Answers how many changed.</summary>
public sealed class MarkGamesForRanking(CatalogAccess access, IGameStore store, AuditedChange changes) : IUseCase<MarkGamesForRankingCommand, int>
{
    public async Task<Result<int>> HandleAsync(MarkGamesForRankingCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        var ids = (command.ModuleIds ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > GameLimits.MaximumMarked) return GameErrors.SelectionInvalid;

        var action = command.Counts ? "learning.game_module.ranking_on" : "learning.game_module.ranking_off";
        var changed = await changes.RunAsync(
            async token => Result<IReadOnlyList<Guid>>.Success(await store.SetCountsForRankingAsync(ids, command.Counts, token)),
            games => [.. games.Select(id => access.Line(action, "game_module", id))],
            cancellationToken);
        return changed.Map(games => games.Count);
    }
}
