using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

public sealed class CreateGameModule(GameLibraryAccess access, IGameModuleStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<CreateGameModuleCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(CreateGameModuleCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Allowed(CatalogPermission.MakeGames, command.OwnerTenantId);
        if (!allowed.IsSuccess) return Result<GameModule>.Failure(allowed.Error);
        var clean = GameRules.Clean(command.Game);
        if (!clean.IsSuccess) return Result<GameModule>.Failure(clean.Error);

        var module = new GameModule(Guid.NewGuid(), clean.Value.Title, command.Game.GameType, clean.Value.Questions, access.Now,
            command.Game.Content, command.OwnerTenantId, command.CountsForRanking, command.Difficulty, access.AuthorId);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.AddAsync(module, cancellationToken);
        await access.WriteAsync("learning.game_module.created", "game_module", module.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<GameModule>.Success(module);
    }
}
