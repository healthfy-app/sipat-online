using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The trainings behind "used N times" of a game of the library.</summary>
public sealed class ListTrainingsWithGame(CatalogAccess access, IGameReads games) : IUseCase<TrainingsWithGameQuery, Page<UsingTraining>>
{
    public async Task<Result<Page<UsingTraining>>> HandleAsync(TrainingsWithGameQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<Page<UsingTraining>>.Success(await games.TrainingsAsync(query.ModuleId, query.List, cancellationToken));
    }
}
