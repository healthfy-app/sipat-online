using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>Keeps a picture for a game of the company (a puzzle, a scene with risks).</summary>
public sealed class AddCompanyGameImage(CompanyGameDoor door, IUseCase<AddGameImageCommand, GameImage> add) : IUseCase<AddCompanyGameImageCommand, GameImage>
{
    public async Task<Result<GameImage>> HandleAsync(AddCompanyGameImageCommand command, CancellationToken cancellationToken)
    {
        var company = await door.EnterToMakeAsync(cancellationToken);
        if (!company.IsSuccess) return company.Error;
        return await add.HandleAsync(new AddGameImageCommand(command.Picture), cancellationToken);
    }
}
