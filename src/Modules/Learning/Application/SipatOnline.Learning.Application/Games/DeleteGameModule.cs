using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Deletes a game, which leaves the trainings it is in. What was already played stays.</summary>
public sealed class DeleteGameModule(CatalogAccess access, IGameStore store, AuditedChange changes) : IUseCase<DeleteGameModuleCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteGameModuleCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.ChangeGame, command.ModuleId);
        if (!permission.IsSuccess) return permission.Error;
        return await changes.RunAsync(
            async token => await store.DeleteAsync(command.ModuleId, token) ? Done.Success : GameErrors.ModuleNotFound,
            _ => access.Line("learning.game_module.deleted", "game_module", command.ModuleId),
            cancellationToken);
    }
}
