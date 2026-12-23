using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

public sealed class DeleteGameModule(GameLibraryAccess access, IGameModuleStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<DeleteGameModuleCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(DeleteGameModuleCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Allowed(CatalogPermission.ChangeGame, command.ModuleId);
        if (!allowed.IsSuccess) return allowed;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await store.DeleteAsync(command.ModuleId, cancellationToken)) return Result<bool>.Failure(GameErrors.ModuleNotFound);
        await access.WriteAsync("learning.game_module.deleted", "game_module", command.ModuleId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
