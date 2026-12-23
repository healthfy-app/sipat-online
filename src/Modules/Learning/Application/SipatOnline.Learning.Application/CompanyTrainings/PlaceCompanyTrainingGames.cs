using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The games between the videos of a company's training: the operation's and its own, never another company's.</summary>
public sealed class PlaceCompanyTrainingGames(
    CompanyTrainingDoor door, IProgramTrainings trainings, IUseCase<PlaceCourseGamesCommand, PlatformCourse> place)
    : IUseCase<PlaceCompanyTrainingGamesCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(PlaceCompanyTrainingGamesCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditActivities, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        var games = (command.Placements ?? []).Select(item => item.ModuleId).ToHashSet();
        if (games.Count > 0 && await trainings.HasForeignGamesAsync(games, open.Value.Training.CompanyId, cancellationToken)) return CompanyGameErrors.NotFound;
        return await place.HandleAsync(new PlaceCourseGamesCommand(command.CourseId, command.Placements), cancellationToken);
    }
}
