using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games between the videos of a training.</summary>
public sealed class PlaceCourseGames(CatalogAccess access, ICourseReads courses, IGameReads games, IGamePlacements places, CourseChanges changes)
    : IUseCase<PlaceCourseGamesCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(PlaceCourseGamesCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingActivities, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        if (command.Placements is not { Count: <= GameLimits.MaximumItems } placements ||
            placements.Any(item => item.AfterVideoCount < 0 || item.AfterVideoCount > course.Videos.Count))
            return GameErrors.PlacementInvalid;
        if (!await games.AllExistAsync(placements.Select(item => item.ModuleId).ToHashSet(), cancellationToken)) return GameErrors.ModuleNotFound;

        return await changes.RunAsync(command.CourseId, "learning.platform_course.modules_changed",
            async token =>
            {
                await places.SetBetweenVideosAsync(command.CourseId, placements, token);
                return true;
            },
            CatalogErrors.CourseNotFound, cancellationToken);
    }
}
