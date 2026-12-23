using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>Deletes a game of the company's own, which leaves its trainings.</summary>
public sealed class DeleteCompanyGame(CompanyGameDoor door, IUseCase<DeleteGameModuleCommand, Done> delete) : IUseCase<DeleteCompanyGameCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteCompanyGameCommand command, CancellationToken cancellationToken)
    {
        var game = await door.EnterToChangeAsync(command.ModuleId, cancellationToken);
        if (!game.IsSuccess) return game.Error;
        return await delete.HandleAsync(new DeleteGameModuleCommand(command.ModuleId), cancellationToken);
    }
}
