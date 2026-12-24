using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A training made from another, with everything it holds: its lessons, videos, games (between and in the middle of them) and picture.</summary>
public sealed class CourseCopying(ICourseStore store, ITrainingGrids grids, ITrainingCheckpoints checkpoints, ICourseCoverStore covers)
{
    /// <param name="copy">The training as it starts, with nothing in it yet.</param>
    public async Task CopyAsync(PlatformCourse source, PlatformCourse copy, CancellationToken cancellationToken)
    {
        await store.AddAsync(copy, cancellationToken);
        var held = (await grids.FindAsync(source.Id, cancellationToken)).Copied();
        await grids.ChangeAsync(copy.Id, _ => held, cancellationToken);
        await checkpoints.SetAsync(copy.Id, await checkpoints.InAsync(source.Id, cancellationToken), cancellationToken);
        if (await covers.FindAsync(source.Id, cancellationToken) is { } cover)
            await covers.SetAsync(copy.Id, cover, source.CoverUpdatedAt ?? copy.CreatedAt, cancellationToken);
    }
}
