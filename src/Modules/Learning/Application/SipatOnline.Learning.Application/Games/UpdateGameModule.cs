using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Changes a game wherever it is used: the operation's, or a company's own when its route let it in.</summary>
public sealed class UpdateGameModule(CatalogAccess access, IGameReads games, IGameStore store, AuditedChange changes)
    : IUseCase<UpdateGameModuleCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(UpdateGameModuleCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.ChangeGame, command.ModuleId);
        if (!permission.IsSuccess) return permission.Error;
        var clean = GameRules.Clean(command.Game);
        if (!clean.IsSuccess) return clean.Error;
        if (await games.FindAsync(command.ModuleId, cancellationToken) is not { } existing) return GameErrors.ModuleNotFound;

        var module = (existing with
        {
            Title = clean.Value.Title,
            GameType = clean.Value.GameType,
            Questions = clean.Value.Questions,
            Content = command.Game.Content,
            CountsForRanking = command.CountsForRanking ?? existing.CountsForRanking,
            Difficulty = command.Difficulty ?? existing.Difficulty
        }).After(existing);
        return await changes.RunAsync(
            async token => await store.UpdateAsync(module, token) ? Result<GameModule>.Success(module) : GameErrors.ModuleNotFound,
            _ => access.Line("learning.game_module.updated", "game_module", module.Id),
            cancellationToken);
    }
}
