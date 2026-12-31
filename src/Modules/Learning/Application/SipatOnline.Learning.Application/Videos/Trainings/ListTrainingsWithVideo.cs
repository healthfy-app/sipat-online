using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Videos.Trainings;

/// <summary>The trainings behind "used in N" of a video of the library.</summary>
public sealed class ListTrainingsWithVideo(CatalogAccess access, IVideoLibraryReads library) : IUseCase<TrainingsWithVideoQuery, Page<UsingTraining>>
{
    public async Task<Result<Page<UsingTraining>>> HandleAsync(TrainingsWithVideoQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<Page<UsingTraining>>.Success(await library.TrainingsAsync(query.VideoId, query.List, cancellationToken));
    }
}
