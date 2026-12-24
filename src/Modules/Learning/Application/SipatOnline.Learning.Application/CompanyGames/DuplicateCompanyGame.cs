using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>A copy of a game the company can use (the operation's, or its own), to change as its own.</summary>
public sealed class DuplicateCompanyGame(CompanyGameDoor door, IGameReads games, IUseCase<CreateGameModuleCommand, GameModule> create)
    : IUseCase<DuplicateCompanyGameCommand, GameModule>
{
    public async Task<Result<GameModule>> HandleAsync(DuplicateCompanyGameCommand command, CancellationToken cancellationToken)
    {
        var company = await door.EnterToMakeAsync(cancellationToken);
        if (!company.IsSuccess) return company.Error;
        if (await games.FindAsync(command.ModuleId, cancellationToken) is not { } source || !source.IsFor(company.Value)) return CompanyGameErrors.NotFound;
        var copy = new GameDefinition(GameRules.CopyTitle(source.Title), source.GameType, source.Questions, source.Content);
        return await create.HandleAsync(
            new CreateGameModuleCommand(copy, company.Value, source.CountsForRanking, source.Difficulty), cancellationToken);
    }
}
