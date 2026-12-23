using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days of a program as the courses they are delivered from.</summary>
public sealed class DayPreparation(
    ITrainingGrids grids,
    ITrainingCheckpoints checkpoints,
    ModelCheckpoints models,
    IVideoLibraryReads library,
    CourseSnapshots snapshots,
    TimeProvider clock)
{
    /// <summary>Builds and checks every day before anything is touched, so a SIPAT is never delivered halfway.</summary>
    /// <param name="contentCourseId">The training they are of. None for a program, which has no training behind it: its videos come with the models' games.</param>
    public async Task<Result<List<PlatformCourse>>> PrepareAsync(IReadOnlyList<ProgramDay> days, Guid? contentCourseId, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        Guid[] videoIds = [.. days.SelectMany(day => day.VideoIds ?? []).Distinct()];
        var known = (await library.FindManyAsync(videoIds, token)).ToDictionary(video => video.Id);
        var grid = contentCourseId is { } training ? await grids.FindAsync(training, token) : TrainingGrid.Empty;
        var stops = contentCourseId is { } courseId ? await checkpoints.InAsync(courseId, token) : await models.OfAsync(videoIds, token);

        var courses = new List<PlatformCourse>(days.Count);
        foreach (var day in days)
        {
            // programs saved before days held videos come back without lists: say what to do instead of failing
            if (day.VideoIds is not { Count: > 0 }) return DistributionErrors.DayEmpty(day.Title);
            if (day.VideoIds.Any(id => !known.ContainsKey(id))) return DistributionErrors.DayVideoGone(day.Title);
            PlatformCourseVideo[] videos = [.. day.VideoIds.Select(id => known[id] with { Checkpoints = stops.GetValueOrDefault(id) ?? [] })];
            if (!CourseSnapshots.HasHouseVideo(videos)) return DistributionErrors.DayEmpty(day.Title);

            var course = new PlatformCourse(day.Id, day.Title, day.Subject, now, PlatformCourseStatus.Published, true, videos,
                grid.PlacesOf(day, first: courses.Count == 0));
            var snapshot = await snapshots.CreateSnapshotAsync(course, token);
            if (!snapshot.IsSuccess) return snapshot.Error;
            courses.Add(course);
        }

        return Result<List<PlatformCourse>>.Success(courses);
    }
}
