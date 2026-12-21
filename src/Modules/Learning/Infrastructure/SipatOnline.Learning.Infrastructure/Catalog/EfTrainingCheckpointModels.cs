using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The videos of a training and the games in the middle they bring from the models (<see cref="TrainingCheckpoints"/>).</summary>
public sealed class EfTrainingCheckpointModels(PlatformDbContext db) : ITrainingCheckpointModels
{
    public async Task<IReadOnlyList<Guid>> VideosOfAsync(Guid courseId, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.CourseId == courseId).Select(link => link.VideoId).ToListAsync(cancellationToken);

    public Task BringFromModelsAsync(Guid courseId, IReadOnlyCollection<Guid> addedVideoIds, CancellationToken cancellationToken) =>
        TrainingCheckpoints.BringFromModelsAsync(db, courseId, addedVideoIds, cancellationToken);
}
