using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The games in the middle of a video of a company's training: the operation's and its own, never another company's.</summary>
public sealed class PlaceCompanyTrainingCheckpoints(
    CompanyTrainingDoor door, IProgramTrainings trainings, IUseCase<PlaceVideoCheckpointsCommand, PlatformCourseVideo> place)
    : IUseCase<PlaceCompanyTrainingCheckpointsCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(PlaceCompanyTrainingCheckpointsCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditActivities, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        var games = (command.Checkpoints ?? []).Select(item => item.ModuleId).ToHashSet();
        if (games.Count > 0 && await trainings.HasForeignGamesAsync(games, open.Value.Training.CompanyId, cancellationToken)) return CompanyGameErrors.NotFound;
        return await place.HandleAsync(new PlaceVideoCheckpointsCommand(command.CourseId, command.VideoId, command.Checkpoints), cancellationToken);
    }
}
