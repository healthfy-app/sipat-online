using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

public sealed class EfTrainingCheckpoints(PlatformDbContext db) : ITrainingCheckpoints
{
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>> InAsync(Guid courseId, CancellationToken cancellationToken) =>
        (await db.PlatformVideoCheckpoints.AsNoTracking().Where(stop => stop.CourseId == courseId)
            .OrderBy(stop => stop.TimeMilliseconds).ToListAsync(cancellationToken))
        .GroupBy(stop => stop.VideoId)
        .ToDictionary(stops => stops.Key, IReadOnlyList<VideoCheckpoint> (stops) => [.. stops.Select(stop => new VideoCheckpoint(stop.TimeMilliseconds, stop.ModuleId))]);

    public async Task<IReadOnlyList<ModelCheckpoint>> InModelsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        await (from stop in db.PlatformVideoCheckpoints.AsNoTracking()
               join model in db.PlatformCourses.AsNoTracking() on stop.CourseId equals model.Id
               where model.TenantId == null && videoIds.Contains(stop.VideoId)
               select new ModelCheckpoint(stop.VideoId, model.Id, model.CreatedAt, new VideoCheckpoint(stop.TimeMilliseconds, stop.ModuleId)))
            .ToListAsync(cancellationToken);

    public async Task SetAsync(Guid courseId, IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>> checkpoints, CancellationToken cancellationToken)
    {
        Guid[] videoIds = [.. checkpoints.Keys];
        var there = await GamesInUse.HoldAsync(db, checkpoints.Values.SelectMany(stops => stops).Select(stop => stop.ModuleId), cancellationToken);
        db.PlatformVideoCheckpoints.RemoveRange(await db.PlatformVideoCheckpoints
            .Where(stop => stop.CourseId == courseId && videoIds.Contains(stop.VideoId)).ToListAsync(cancellationToken));
        db.PlatformVideoCheckpoints.AddRange(checkpoints.SelectMany(video => video.Value.Where(stop => there.Contains(stop.ModuleId)).Select(stop => new PlatformVideoCheckpointEntity
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            VideoId = video.Key,
            ModuleId = stop.ModuleId,
            TimeMilliseconds = stop.TimeMilliseconds,
        })));
    }
}
