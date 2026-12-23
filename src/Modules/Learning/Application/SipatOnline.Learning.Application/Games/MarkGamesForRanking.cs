using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Marks many games at once as counting for the ranking, or not: the library has hundreds of them.</summary>
public sealed class MarkGamesForRanking(GameLibraryAccess access, IGameModuleStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<MarkGamesForRankingCommand, int>
{
    public async Task<Result<int>> HandleAsync(MarkGamesForRankingCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Operation();
        if (!allowed.IsSuccess) return Result<int>.Failure(allowed.Error);
        var ids = (command.ModuleIds ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > GameLimits.MaximumMarked) return Result<int>.Failure(GameErrors.SelectionInvalid);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var changed = await store.SetCountsForRankingAsync(ids, command.Counts, cancellationToken);
        await access.WriteAsync(command.Counts ? "learning.game_module.ranking_on" : "learning.game_module.ranking_off", "game_module",
            ids.Length == 1 ? ids[0].ToString("D") : $"{ids.Length} games", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<int>.Success(changed);
    }
}
