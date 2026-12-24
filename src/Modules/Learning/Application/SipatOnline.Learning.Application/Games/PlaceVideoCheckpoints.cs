using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games in the middle of a video, in one training: the same video elsewhere keeps its own.</summary>
public sealed class PlaceVideoCheckpoints(
    CatalogAccess access, ICourseReads courses, GamesOfTraining games, ITrainingGrids grids, ITrainingCheckpoints stops, AuditedChange changes)
    : IUseCase<PlaceVideoCheckpointsCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(PlaceVideoCheckpointsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingActivities, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        return await changes.RunAsync(
            token => PlaceAsync(command, token),
            _ => access.Line("learning.platform_course.video_checkpoints_changed", "platform_course_video", command.VideoId),
            cancellationToken);
    }

    /// <summary>The training is held before it is read: a video being taken out of it takes its games with it, these too.</summary>
    private async Task<Result<PlatformCourseVideo>> PlaceAsync(PlaceVideoCheckpointsCommand command, CancellationToken cancellationToken)
    {
        await grids.HoldAsync(command.CourseId, cancellationToken);
        var course = await courses.FindAsync(command.CourseId, cancellationToken);
        if (course?.Videos.FirstOrDefault(item => item.Id == command.VideoId) is not { } video) return GameErrors.VideoNotInTraining;
        if (video.Provider != VideoProvider.Sipat) return GameErrors.ExternalNoCheckpoints;
        if (command.Checkpoints is not { Count: <= GameLimits.MaximumItems } checkpoints ||
            checkpoints.Any(item => item.TimeMilliseconds < 1 || item.TimeMilliseconds > video.DurationMilliseconds))
            return GameErrors.CheckpointInvalid;
        if (await games.RefuseAsync(checkpoints.Select(item => item.ModuleId).ToHashSet(), course, cancellationToken) is { } refused) return refused;
        var ordered = checkpoints.OrderBy(item => item.TimeMilliseconds).ToArray();
        await stops.SetAsync(
            command.CourseId, new Dictionary<Guid, IReadOnlyList<VideoCheckpoint>> { [command.VideoId] = ordered }, cancellationToken);
        return Result<PlatformCourseVideo>.Success(video with { Checkpoints = ordered });
    }
}
