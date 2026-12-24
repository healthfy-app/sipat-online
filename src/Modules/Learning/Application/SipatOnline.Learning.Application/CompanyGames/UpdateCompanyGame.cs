using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>Changes a game of the company's own.</summary>
public sealed class UpdateCompanyGame(CompanyGameDoor door, IUseCase<UpdateGameModuleCommand, GameModule> update)
    : IUseCase<UpdateCompanyGameCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(UpdateCompanyGameCommand command, CancellationToken cancellationToken)
    {
        var game = await door.EnterToChangeAsync(command.ModuleId, cancellationToken);
        if (!game.IsSuccess) return game.Error;
        return await update.HandleAsync(
            new UpdateGameModuleCommand(command.ModuleId, command.Game, command.CountsForRanking, command.Difficulty), cancellationToken);
    }
}
