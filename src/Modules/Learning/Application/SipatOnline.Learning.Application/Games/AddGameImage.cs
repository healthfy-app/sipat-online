using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Keeps a picture for a game (a puzzle, a scene with risks): the operation's, or of a company that may make games.</summary>
public sealed class AddGameImage(CatalogAccess access, IGameImages images) : IUseCase<AddGameImageCommand, GameImage>
{
    public async Task<Result<GameImage>> HandleAsync(AddGameImageCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.MakeGames, access.CurrentCompanyId);
        if (!permission.IsSuccess) return permission.Error;
        if (command.Picture is not { } picture || !CoverImageRules.IsSizeValid(picture.LongLength)) return GameErrors.ImageSizeInvalid;
        if (CoverImageRules.TypeOf(picture) is not { } contentType) return GameErrors.ImageContentInvalid;

        var image = new GameImage(Guid.NewGuid(), contentType, picture, access.Now);
        await images.AddAsync(image, cancellationToken);
        return Result<GameImage>.Success(image);
    }
}
