using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>
/// The Títulos and videos of a company's training, in the video editor. A video new in the training brings the games in
/// the middle it has in the operation's models, in the same transaction: the change and the games go together or not at all.
/// </summary>
public sealed class SetCompanyTrainingStructure(
    CompanyTrainingDoor door, BlockedVideos blocked, IUseCase<SetCourseStructureCommand, PlatformCourse> structure,
    ITrainingGrids grids, ModelCheckpoints models, IApplicationUnitOfWork unitOfWork)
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
        // held before it is read: what is new in it is what this change brings, not what someone else saved a moment ago
        await grids.HoldAsync(command.CourseId, cancellationToken);
        var before = (await grids.FindAsync(command.CourseId, cancellationToken)).Videos.Select(video => video.VideoId).ToArray();
        var set = await structure.HandleAsync(new SetCourseStructureCommand(command.CourseId, command.Lessons), cancellationToken);
        if (!set.IsSuccess) return set;

        await models.BringAsync(command.CourseId, [.. set.Value.Videos.Select(video => video.Id).Except(before)], cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return set;
    }
}
