using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

public sealed class EfCourseContentStore(PlatformDbContext db) : ICourseContentStore
{
    public async Task<bool> SetStructureAsync(Guid courseId, IReadOnlyList<CourseLessonDraft> lessons, CancellationToken cancellationToken)
    {
        if (!await ExistAsync(lessons.SelectMany(lesson => lesson.Videos).Select(video => video.VideoId).ToArray(), cancellationToken)) return false;

        var oldLessons = await db.PlatformCourseLessons.Where(lesson => lesson.CourseId == courseId)
            .ToDictionaryAsync(lesson => lesson.Id, cancellationToken);
        var oldLinks = await LinksAsync(courseId, cancellationToken);
        db.PlatformCourseVideoLinks.RemoveRange(oldLinks);

        var kept = new HashSet<Guid>();
        var links = new List<PlatformCourseVideoLinkEntity>();
        for (var position = 0; position < lessons.Count; position++)
        {
            var draft = lessons[position];
            var lesson = draft.Id is { } id ? oldLessons.GetValueOrDefault(id) : null;
            if (lesson is null)
            {
                lesson = new PlatformCourseLessonEntity { Id = Guid.NewGuid(), CourseId = courseId, Title = draft.Title };
                db.PlatformCourseLessons.Add(lesson);
            }

            lesson.Title = draft.Title;
            lesson.Description = draft.Description;
            lesson.Position = position;
            kept.Add(lesson.Id);
            foreach (var video in draft.Videos) links.Add(Link(courseId, video.VideoId, links.Count, lesson.Id, video.TitleOverride));
        }

        db.PlatformCourseLessons.RemoveRange(oldLessons.Values.Where(lesson => !kept.Contains(lesson.Id)));
        await SaveAsync(courseId, oldLinks, links, cancellationToken);
        return true;
    }

    public async Task<bool> SetVideosAsync(Guid courseId, IReadOnlyList<Guid> videoIds, CancellationToken cancellationToken)
    {
        if (!await ExistAsync(videoIds, cancellationToken)) return false;

        var oldLinks = await LinksAsync(courseId, cancellationToken);
        var previous = oldLinks.ToDictionary(link => link.VideoId);
        db.PlatformCourseVideoLinks.RemoveRange(oldLinks);
        Guid? lastLesson = videoIds.Count > 0 ? await LastLesson.OfAsync(db, courseId, cancellationToken) : null;
        var links = videoIds
            .Select((videoId, position) =>
            {
                var before = previous.GetValueOrDefault(videoId);
                return Link(courseId, videoId, position, before?.LessonId ?? lastLesson, before?.TitleOverride);
            })
            .ToList();
        await SaveAsync(courseId, oldLinks, links, cancellationToken);
        return true;
    }

    private async Task<bool> ExistAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideos.CountAsync(video => videoIds.Contains(video.Id), cancellationToken) == videoIds.Count;

    private Task<List<PlatformCourseVideoLinkEntity>> LinksAsync(Guid courseId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideoLinks.Where(link => link.CourseId == courseId).OrderBy(link => link.Position).ToListAsync(cancellationToken);

    private static PlatformCourseVideoLinkEntity Link(Guid courseId, Guid videoId, int position, Guid? lessonId, string? titleOverride) =>
        new() { CourseId = courseId, VideoId = videoId, Position = position, LessonId = lessonId, TitleOverride = titleOverride };

    private async Task SaveAsync(
        Guid courseId, List<PlatformCourseVideoLinkEntity> oldLinks, List<PlatformCourseVideoLinkEntity> links, CancellationToken cancellationToken)
    {
        db.PlatformCourseVideoLinks.AddRange(links);
        await MoveGamesAsync(courseId, Placed(oldLinks), Placed(links), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // a video taken out of a training takes its games in the middle with it (put back, it starts without them)
        await db.PlatformVideoCheckpoints
            .Where(checkpoint => checkpoint.CourseId == courseId
                && !db.PlatformCourseVideoLinks.Any(link => link.CourseId == courseId && link.VideoId == checkpoint.VideoId))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static PlacedVideo[] Placed(IEnumerable<PlatformCourseVideoLinkEntity> links) =>
        links.Select(link => new PlacedVideo(link.VideoId, link.LessonId)).ToArray();

    private async Task MoveGamesAsync(
        Guid courseId, IReadOnlyList<PlacedVideo> before, IReadOnlyList<PlacedVideo> after, CancellationToken cancellationToken)
    {
        if (!GamePlaces.HaveToMove(before, after)) return;
        var games = await db.PlatformCourseModuleLinks
            .Where(link => link.CourseId == courseId && link.AfterVideoCount > 0)
            .ToListAsync(cancellationToken);
        foreach (var game in games)
        {
            var place = GamePlaces.Move(before, after, game.AfterVideoCount);
            if (place > 0) game.AfterVideoCount = place;
            else db.PlatformCourseModuleLinks.Remove(game);
        }
    }
}
