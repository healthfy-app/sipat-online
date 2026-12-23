using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Infrastructure.Catalog;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>Reads what the days of a training are built from: its videos, its games and the games in the middle of each video.</summary>
public sealed class EfDayContentReads(PlatformDbContext db) : IDayContentReads
{
    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>> CheckpointsFromModelsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken token) =>
        TrainingCheckpoints.FromModelsAsync(db, videoIds, token);

    public Task<IReadOnlyList<VideoCheckpoint>> CheckpointsInAsync(Guid courseId, Guid videoId, CancellationToken token) =>
        TrainingCheckpoints.InAsync(db, courseId, videoId, token);

    public async Task<IReadOnlyList<Guid>> VideosAsync(Guid courseId, CancellationToken token) =>
        await db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.CourseId == courseId)
            .OrderBy(link => link.Position).Select(link => link.VideoId).ToListAsync(token);

    public async Task<IReadOnlyList<CourseModulePlacement>> GamesAsync(Guid courseId, CancellationToken token) =>
        await db.PlatformCourseModuleLinks.AsNoTracking().Where(link => link.CourseId == courseId)
            .OrderBy(link => link.AfterVideoCount).ThenBy(link => link.Order)
            .Select(link => new CourseModulePlacement(link.ModuleId, link.AfterVideoCount)).ToListAsync(token);
}
