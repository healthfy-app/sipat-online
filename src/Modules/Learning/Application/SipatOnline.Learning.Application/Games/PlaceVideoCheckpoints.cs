using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games in the middle of a video, in one training: the same video elsewhere keeps its own.</summary>
public sealed class PlaceVideoCheckpoints(GameLibraryAccess access, IGameModuleStore store, IPlatformCourseCatalogStore catalog, IApplicationUnitOfWork unitOfWork)
    : IUseCase<PlaceVideoCheckpointsCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(PlaceVideoCheckpointsCommand command, CancellationToken cancellationToken)
    {
        var allowed = access.Allowed(CatalogPermission.TrainingActivities, command.CourseId);
        if (!allowed.IsSuccess) return Result<PlatformCourseVideo>.Failure(allowed.Error);
        var course = await catalog.FindCourseAsync(command.CourseId, cancellationToken);
        var video = course?.Videos.FirstOrDefault(item => item.Id == command.VideoId);
        if (video is null) return Result<PlatformCourseVideo>.Failure(GameErrors.VideoNotInTraining);
        if (video.Provider != VideoProvider.Sipat) return Result<PlatformCourseVideo>.Failure(GameErrors.ExternalNoCheckpoints);
        var checkpoints = command.Checkpoints;
        if (checkpoints is null || checkpoints.Count > GameLimits.MaximumItems ||
            checkpoints.Any(item => item.TimeMilliseconds < 1 || item.TimeMilliseconds > video.DurationMilliseconds))
            return Result<PlatformCourseVideo>.Failure(GameErrors.CheckpointInvalid);
        if (!await store.AllExistAsync(checkpoints.Select(item => item.ModuleId).Distinct().ToArray(), cancellationToken))
            return Result<PlatformCourseVideo>.Failure(GameErrors.ModuleNotFound);

        var ordered = checkpoints.OrderBy(item => item.TimeMilliseconds).ToArray();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.SetVideoCheckpointsAsync(command.CourseId, command.VideoId, ordered, cancellationToken);
        await access.WriteAsync("learning.platform_course.video_checkpoints_changed", "platform_course_video", command.VideoId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformCourseVideo>.Success(video with { Checkpoints = ordered });
    }
}
