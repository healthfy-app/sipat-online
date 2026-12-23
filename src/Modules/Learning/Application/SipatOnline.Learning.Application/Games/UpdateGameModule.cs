using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

public sealed class UpdateGameModule(GameLibraryAccess access, IGameModuleStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<UpdateGameModuleCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(UpdateGameModuleCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Allowed(CatalogPermission.ChangeGame, command.ModuleId);
        if (!allowed.IsSuccess) return Result<GameModule>.Failure(allowed.Error);
        var clean = GameRules.Clean(command.Game);
        if (!clean.IsSuccess) return Result<GameModule>.Failure(clean.Error);
        var existing = await store.FindAsync(command.ModuleId, cancellationToken);
        if (existing is null) return Result<GameModule>.Failure(GameErrors.ModuleNotFound);

        var module = existing with
        {
            Title = clean.Value.Title,
            GameType = command.Game.GameType,
            Questions = clean.Value.Questions,
            Content = command.Game.Content,
            CountsForRanking = command.CountsForRanking ?? existing.CountsForRanking,
            Difficulty = command.Difficulty ?? existing.Difficulty
        };
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.UpdateAsync(module, cancellationToken);
        await access.WriteAsync("learning.game_module.updated", "game_module", command.ModuleId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<GameModule>.Success(module);
    }
}
