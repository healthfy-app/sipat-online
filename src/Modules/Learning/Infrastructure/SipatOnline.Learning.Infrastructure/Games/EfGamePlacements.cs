using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Games;

namespace SipatOnline.Learning.Infrastructure.Games;

public sealed class EfGamePlacements(PlatformDbContext db) : IGamePlacements
{
    public async Task SetBetweenVideosAsync(Guid courseId, IReadOnlyList<CourseModulePlacement> placements, CancellationToken cancellationToken)
    {
        db.PlatformCourseModuleLinks.RemoveRange(
            await db.PlatformCourseModuleLinks.Where(link => link.CourseId == courseId).ToListAsync(cancellationToken));
        db.PlatformCourseModuleLinks.AddRange(placements.Select((placement, order) => new PlatformCourseModuleLinkEntity
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ModuleId = placement.ModuleId,
            AfterVideoCount = placement.AfterVideoCount,
            Order = order
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetInTheMiddleAsync(
        Guid courseId, Guid videoId, IReadOnlyList<VideoCheckpoint> checkpoints, CancellationToken cancellationToken)
    {
        db.PlatformVideoCheckpoints.RemoveRange(await db.PlatformVideoCheckpoints
            .Where(checkpoint => checkpoint.CourseId == courseId && checkpoint.VideoId == videoId).ToListAsync(cancellationToken));
        db.PlatformVideoCheckpoints.AddRange(checkpoints.Select(checkpoint => new PlatformVideoCheckpointEntity
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            VideoId = videoId,
            ModuleId = checkpoint.ModuleId,
            TimeMilliseconds = checkpoint.TimeMilliseconds
        }));
        await db.SaveChangesAsync(cancellationToken);
    }
}
