using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games between the videos of a training.</summary>
public sealed class PlaceCourseGames(CatalogAccess access, GamesOfTraining games, CourseChanges changes)
    : IUseCase<PlaceCourseGamesCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(PlaceCourseGamesCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingActivities, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        if (command.Placements is not { Count: <= GameLimits.MaximumItems } placements) return GameErrors.PlacementInvalid;

        return await changes.OfGridAsync(command.CourseId, "learning.platform_course.modules_changed",
            async (course, token) =>
            {
                if (placements.Any(item => !course.Has(item))) return GameErrors.PlacementInvalid;
                return await games.RefuseAsync(placements.Select(item => item.ModuleId).ToHashSet(), course, token);
            },
            grid => grid.WithGames(placements), cancellationToken);
    }
}
