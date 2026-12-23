using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The Títulos and videos of a company's training, in the video editor. A video new in the training brings the games in
/// the middle it has in the operation's models, in the same transaction: the change and the games go together or not at all.
/// </summary>
public sealed class SetTrainingStructure(CourseStructure structure, ITrainingCheckpointModels checkpoints, IApplicationUnitOfWork unitOfWork)
    : IUseCase<SetTrainingStructureCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetTrainingStructureCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var before = await checkpoints.VideosOfAsync(command.CourseId, cancellationToken);
        var set = await structure.SetStructureAsync(command.CourseId, command.Lessons, cancellationToken);
        if (!set.IsSuccess) return set;

        var added = set.Value.Videos.Select(video => video.Id).Except(before).ToArray();
        if (added.Length > 0) await checkpoints.BringFromModelsAsync(command.CourseId, added, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return set;
    }
}
