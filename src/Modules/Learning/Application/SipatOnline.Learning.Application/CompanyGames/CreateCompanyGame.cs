using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>Makes a game of the company's own, private to it.</summary>
public sealed class CreateCompanyGame(CompanyGameDoor door, IUseCase<CreateGameModuleCommand, GameModule> create)
    : IUseCase<CreateCompanyGameCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(CreateCompanyGameCommand command, CancellationToken cancellationToken)
    {
        var company = await door.EnterToMakeAsync(cancellationToken);
        if (!company.IsSuccess) return company.Error;
        return await create.HandleAsync(
            new CreateGameModuleCommand(command.Game, company.Value, command.CountsForRanking, command.Difficulty), cancellationToken);
    }
}
