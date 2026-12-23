using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games between the videos of a training.</summary>
public sealed class PlaceCourseGames(GameLibraryAccess access, IGameModuleStore store, IPlatformCourseCatalogStore catalog, IApplicationUnitOfWork unitOfWork)
    : IUseCase<PlaceCourseGamesCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(PlaceCourseGamesCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Allowed(CatalogPermission.TrainingActivities, command.CourseId);
        if (!allowed.IsSuccess) return Result<PlatformCourse>.Failure(allowed.Error);
        var course = await catalog.FindCourseAsync(command.CourseId, cancellationToken);
        if (course is null) return Result<PlatformCourse>.Failure(CatalogErrors.CourseNotFound);
        var placements = command.Placements;
        if (placements is null || placements.Count > GameLimits.MaximumItems ||
            placements.Any(item => item.AfterVideoCount < 0 || item.AfterVideoCount > course.Videos.Count))
            return Result<PlatformCourse>.Failure(GameErrors.PlacementInvalid);
        if (!await store.AllExistAsync(placements.Select(item => item.ModuleId).Distinct().ToArray(), cancellationToken))
            return Result<PlatformCourse>.Failure(GameErrors.ModuleNotFound);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.SetCoursePlacementsAsync(command.CourseId, placements, cancellationToken);
        await access.WriteAsync("learning.platform_course.modules_changed", "platform_course", command.CourseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var refreshed = await catalog.FindCourseAsync(command.CourseId, cancellationToken);
        return refreshed is null ? Result<PlatformCourse>.Failure(CatalogErrors.CourseNotFound) : Result<PlatformCourse>.Success(refreshed);
    }
}
