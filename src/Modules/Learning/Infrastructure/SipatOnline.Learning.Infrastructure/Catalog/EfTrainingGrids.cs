using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>
/// The grid of a training in its rows: its Títulos, videos and games. Only what changed is written, and a row that was
/// not read with the grid (someone else put it there meanwhile) is never taken out.
/// </summary>
public sealed class EfTrainingGrids(PlatformDbContext db, ITrainingRecords records) : ITrainingGrids
{
    public async Task<TrainingGrid> FindAsync(Guid courseId, CancellationToken cancellationToken) => GridRows.Grid(
        await Lessons(courseId).AsNoTracking().ToListAsync(cancellationToken),
        await Videos(courseId).AsNoTracking().ToListAsync(cancellationToken),
        await Games(courseId).AsNoTracking().ToListAsync(cancellationToken));

    public async Task<IReadOnlySet<Guid>> TakenAsync(Guid courseId, IReadOnlyCollection<Guid> lessonIds, CancellationToken cancellationToken) =>
        (await db.PlatformCourseLessons.Where(lesson => lessonIds.Contains(lesson.Id) && lesson.CourseId != courseId)
            .Select(lesson => lesson.Id).ToListAsync(cancellationToken)).ToHashSet();

    public async Task HoldAsync(Guid courseId, CancellationToken cancellationToken)
    {
        // the training first, then its content: the order in which saving its days takes them, so neither waits for the other forever
        await records.HoldByContentAsync(courseId, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM learning."PlatformCourses" WHERE "Id" = {courseId} FOR NO KEY UPDATE""", cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ChangeAsync(Guid courseId, Func<TrainingGrid, TrainingGrid> change, CancellationToken cancellationToken)
    {
        await HoldAsync(courseId, cancellationToken);
        var lessons = await Lessons(courseId).ToListAsync(cancellationToken);
        var videos = await Videos(courseId).ToListAsync(cancellationToken);
        var games = await Games(courseId).ToListAsync(cancellationToken);
        var before = GridRows.Grid(lessons, videos, games);
        var after = change(before);

        if (!after.Games.SequenceEqual(before.Games))
        {
            var there = await GamesInUse.HoldAsync(db, before.Games.Concat(after.Games).Select(game => game.ModuleId), cancellationToken);
            db.PlatformCourseModuleLinks.RemoveRange(games.Where(link => there.Contains(link.ModuleId)));
            db.PlatformCourseModuleLinks.AddRange(after.Games.Where(game => there.Contains(game.ModuleId)).Select(game => game.ToEntity(courseId)));
        }

        WriteVideos(courseId, videos, after.Videos);
        WriteLessons(courseId, lessons, after.Lessons);

        Guid[] had = [.. before.Videos.Select(video => video.VideoId)];
        Guid[] has = [.. after.Videos.Select(video => video.VideoId)];
        // only what this change took out: a video someone else put there meanwhile keeps its games in the middle
        Guid[] gone = [.. had.Except(has)];
        if (gone.Length > 0)
            db.PlatformVideoCheckpoints.RemoveRange(await db.PlatformVideoCheckpoints
                .Where(stop => stop.CourseId == courseId && gone.Contains(stop.VideoId)).ToListAsync(cancellationToken));
        return [.. has.Except(had)];
    }

    private void WriteLessons(Guid courseId, List<PlatformCourseLessonEntity> rows, IReadOnlyList<GridLesson> lessons)
    {
        var known = rows.ToDictionary(row => row.Id);
        foreach (var (position, lesson) in lessons.Index())
        {
            if (!known.TryGetValue(lesson.Id, out var row))
            {
                known[lesson.Id] = row = new PlatformCourseLessonEntity { Id = lesson.Id, CourseId = courseId };
                db.PlatformCourseLessons.Add(row);
            }

            (row.Title, row.Description, row.Date, row.Subject, row.Position) = (lesson.Title, lesson.Description, lesson.Date, lesson.Subject, position);
        }

        db.PlatformCourseLessons.RemoveRange(rows.ExceptBy(lessons.Select(lesson => lesson.Id), row => row.Id));
    }

    private void WriteVideos(Guid courseId, List<PlatformCourseVideoLinkEntity> rows, IReadOnlyList<PlacedVideo> videos)
    {
        var known = rows.ToDictionary(row => row.VideoId);
        foreach (var (position, video) in videos.Index())
        {
            if (!known.TryGetValue(video.VideoId, out var row))
            {
                known[video.VideoId] = row = new PlatformCourseVideoLinkEntity { CourseId = courseId, VideoId = video.VideoId };
                db.PlatformCourseVideoLinks.Add(row);
            }

            (row.LessonId, row.TitleOverride, row.Position) = (video.LessonId, video.Title, position);
        }

        db.PlatformCourseVideoLinks.RemoveRange(rows.ExceptBy(videos.Select(video => video.VideoId), row => row.VideoId));
    }

    private IQueryable<PlatformCourseLessonEntity> Lessons(Guid courseId) =>
        db.PlatformCourseLessons.Where(lesson => lesson.CourseId == courseId).OrderBy(lesson => lesson.Position).ThenBy(lesson => lesson.Id);

    private IQueryable<PlatformCourseVideoLinkEntity> Videos(Guid courseId) =>
        db.PlatformCourseVideoLinks.Where(link => link.CourseId == courseId).OrderBy(link => link.Position);

    private IQueryable<PlatformCourseModuleLinkEntity> Games(Guid courseId) =>
        db.PlatformCourseModuleLinks.Where(link => link.CourseId == courseId).OrderBy(link => link.AfterVideoCount).ThenBy(link => link.Order);
}
