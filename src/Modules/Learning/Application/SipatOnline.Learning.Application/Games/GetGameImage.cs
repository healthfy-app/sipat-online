using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The picture of a game, for whoever plays it: the operation, a company's administrator and the participant play the same game.</summary>
public sealed class GetGameImage(IGameImages images) : IUseCase<GetGameImageQuery, GameImage>
{
    public async Task<Result<GameImage>> HandleAsync(GetGameImageQuery query, CancellationToken cancellationToken) =>
        await images.FindAsync(query.ImageId, cancellationToken) is { } image ? Result<GameImage>.Success(image) : GameErrors.ImageNotFound;
}
