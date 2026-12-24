using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days of a training as the courses they are delivered from.</summary>
public sealed class DayPreparation(
    ITrainingGrids grids,
    ITrainingCheckpoints checkpoints,
    IVideoLibraryReads library,
    CourseSnapshots snapshots,
    TimeProvider clock)
{
    /// <summary>Builds and checks every day before anything is touched, so a training is never delivered halfway.</summary>
    /// <param name="courseId">The content of the training: where its games open, and the ones in the middle of its videos.</param>
    public async Task<Result<IReadOnlyList<PreparedDay>>> PrepareAsync(IReadOnlyList<ProgramDay> days, Guid courseId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        Guid[] videoIds = [.. days.SelectMany(day => day.VideoIds).Distinct()];
        var known = (await library.FindManyAsync(videoIds, cancellationToken)).ToDictionary(video => video.Id);
        var grid = await grids.FindAsync(courseId, cancellationToken);
        var stops = await checkpoints.InAsync(courseId, cancellationToken);

        var prepared = new List<PreparedDay>(days.Count);
        foreach (var day in days)
        {
            if (day.VideoIds.Count == 0) return Refused(DistributionErrors.DayEmpty(day.Title));
            if (day.VideoIds.Any(id => !known.ContainsKey(id))) return Refused(DistributionErrors.DayVideoGone(day.Title));
            PlatformCourseVideo[] videos = [.. day.VideoIds.Select(id => known[id] with { Checkpoints = stops.GetValueOrDefault(id) ?? [] })];
            if (!CatalogVideoKinds.HasHouseVideo(videos)) return Refused(DistributionErrors.DayEmpty(day.Title));

            var course = new PlatformCourse(day.Id, day.Title, day.Subject, now, PlatformCourseStatus.Published, true, videos,
                grid.PlacesOf(day, first: prepared.Count == 0));
            var snapshot = await snapshots.CreateSnapshotAsync(course, cancellationToken);
            if (!snapshot.IsSuccess) return Refused(snapshot.Error);
            prepared.Add(new PreparedDay(course, snapshot.Value));
        }

        return Result<IReadOnlyList<PreparedDay>>.Success(prepared);
    }

    private static Result<IReadOnlyList<PreparedDay>> Refused(DomainError error) => Result<IReadOnlyList<PreparedDay>>.Failure(error);
}
