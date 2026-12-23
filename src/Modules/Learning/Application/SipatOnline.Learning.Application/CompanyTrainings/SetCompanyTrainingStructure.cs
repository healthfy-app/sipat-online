using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>
/// The Títulos and videos of a company's training, in the video editor. A video new in the training brings the games in
/// the middle it has in the operation's models, in the same transaction: the change and the games go together or not at all.
/// </summary>
public sealed class SetCompanyTrainingStructure(
    CompanyTrainingDoor door, BlockedVideos blocked, IUseCase<SetCourseStructureCommand, PlatformCourse> structure,
    ITrainingCheckpointModels checkpoints, IApplicationUnitOfWork unitOfWork)
    : IUseCase<SetCompanyTrainingStructureCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetCompanyTrainingStructureCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditGrid, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        // only the videos the company can use, the same rule the days follow
        var kept = await blocked.ListAsync(cancellationToken);
        if ((command.Lessons ?? []).SelectMany(lesson => lesson.Videos).Any(video => kept.Contains(video.VideoId)))
            return CompanyTrainingErrors.VideoNotAllowed;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var before = await checkpoints.VideosOfAsync(command.CourseId, cancellationToken);
        var set = await structure.HandleAsync(new SetCourseStructureCommand(command.CourseId, command.Lessons), cancellationToken);
        if (!set.IsSuccess) return set;

        var added = set.Value.Videos.Select(video => video.Id).Except(before).ToArray();
        if (added.Length > 0) await checkpoints.BringFromModelsAsync(command.CourseId, added, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return set;
    }
}
