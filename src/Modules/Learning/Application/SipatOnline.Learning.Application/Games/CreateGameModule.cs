using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Makes a game: one of the operation's library, or a company's own when its route let it in.</summary>
public sealed class CreateGameModule(CatalogAccess access, IGameStore store, AuditedChange changes) : IUseCase<CreateGameModuleCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(CreateGameModuleCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.MakeGames, command.OwnerTenantId);
        if (!permission.IsSuccess) return permission.Error;
        var clean = GameRules.Clean(command.Game);
        if (!clean.IsSuccess) return clean.Error;

        var module = new GameModule(Guid.NewGuid(), clean.Value.Title, clean.Value.GameType, clean.Value.Questions, access.Now,
            command.Game.Content, command.OwnerTenantId, command.CountsForRanking, command.Difficulty, access.AuthorId).AsNew();
        return await changes.RunAsync(
            async token =>
            {
                await store.AddAsync(module, token);
                return Result<GameModule>.Success(module);
            },
            _ => access.Line("learning.game_module.created", "game_module", module.Id),
            cancellationToken);
    }
}
