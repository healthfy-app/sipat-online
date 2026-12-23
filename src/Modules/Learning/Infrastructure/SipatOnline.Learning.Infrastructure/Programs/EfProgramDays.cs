using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Infrastructure.Catalog;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>
/// The days of a training kept as its Títulos: one per Título, with its name, date and assunto, its videos in order
/// and the activities placed among them. A day's id is its Título's id.
/// </summary>
public sealed class EfProgramDays(PlatformDbContext db) : IProgramDays
{
    public async Task<IReadOnlyList<ProgramDay>> ReadAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var lessons = await db.PlatformCourseLessons.AsNoTracking().Where(lesson => lesson.CourseId == courseId)
            .OrderBy(lesson => lesson.Position).ThenBy(lesson => lesson.Id).ToListAsync(cancellationToken);
        if (lessons.Count == 0) return [];
        var links = await db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.CourseId == courseId)
            .OrderBy(link => link.Position).ToListAsync(cancellationToken);
        var modules = await db.PlatformCourseModuleLinks.AsNoTracking().Where(link => link.CourseId == courseId)
            .OrderBy(link => link.AfterVideoCount).ThenBy(link => link.Order).ToListAsync(cancellationToken);

        var result = new List<ProgramDay>(lessons.Count);
        foreach (var range in LessonRange.Of(lessons, links))
        {
            var held = modules.Where(link => range.Holds(link.AfterVideoCount)).ToArray();
            var gameIds = held.Select(link => link.ModuleId).Distinct().ToArray();
            // where each one opens in the day, counted from the day's first video, as the participant gets it
            var places = held.Select(link => new ProgramGamePlace(link.ModuleId, Math.Clamp(link.AfterVideoCount - range.Start, 0, range.VideoIds.Length))).ToArray();
            result.Add(new ProgramDay(range.Lesson.Id, range.Lesson.Title, range.Lesson.Date, range.Lesson.Subject, range.VideoIds, gameIds, places));
        }
        return result;
    }

    /// <summary>
    /// Writes the days as the training's Títulos: a day that was there keeps its Título (same id), a new one gets its own,
    /// one taken out goes away. The videos follow in order, with the name each has in this training. An activity goes
    /// where the board put it; one it gives no place stays as far from the day's first video as it was, and a new one
    /// comes after the day's last video.
    /// </summary>
    public async Task WriteAsync(Guid courseId, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken)
    {
        var lessons = await db.PlatformCourseLessons.Where(lesson => lesson.CourseId == courseId)
            .OrderBy(lesson => lesson.Position).ThenBy(lesson => lesson.Id).ToListAsync(cancellationToken);
        var links = await db.PlatformCourseVideoLinks.Where(link => link.CourseId == courseId).OrderBy(link => link.Position).ToListAsync(cancellationToken);
        var modules = await db.PlatformCourseModuleLinks.Where(link => link.CourseId == courseId).ToListAsync(cancellationToken);

        // how far into its day each activity was, before anything moves
        var offsets = new Dictionary<(Guid LessonId, Guid ModuleId), int>();
        foreach (var range in LessonRange.Of(lessons, links))
            foreach (var link in modules.Where(link => range.Holds(link.AfterVideoCount)))
                offsets.TryAdd((range.Lesson.Id, link.ModuleId), Math.Clamp(link.AfterVideoCount - range.Start, 0, range.VideoIds.Length));

        var kept = await WriteLessonsAsync(courseId, days, lessons, cancellationToken);
        var placed = await WriteVideosAsync(courseId, days, kept, links, cancellationToken);
        db.PlatformVideoCheckpoints.RemoveRange(await db.PlatformVideoCheckpoints
            .Where(checkpoint => checkpoint.CourseId == courseId && !placed.Contains(checkpoint.VideoId)).ToListAsync(cancellationToken));
        WriteGames(courseId, days, kept, modules, offsets);
    }

    public async Task CopyCheckpointsAsync(Guid fromCourseId, Guid toCourseId, IReadOnlySet<Guid> keptVideos, CancellationToken cancellationToken)
    {
        db.PlatformVideoCheckpoints.RemoveRange(await db.PlatformVideoCheckpoints.Where(stop => stop.CourseId == toCourseId).ToListAsync(cancellationToken));
        db.PlatformVideoCheckpoints.AddRange((await db.PlatformVideoCheckpoints.AsNoTracking().Where(stop => stop.CourseId == fromCourseId).ToListAsync(cancellationToken))
            .Where(stop => keptVideos.Contains(stop.VideoId))
            .Select(stop => new PlatformVideoCheckpointEntity
            {
                Id = Guid.NewGuid(),
                CourseId = toCourseId,
                VideoId = stop.VideoId,
                ModuleId = stop.ModuleId,
                TimeMilliseconds = stop.TimeMilliseconds,
            }));
    }

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private async Task<List<PlatformCourseLessonEntity>> WriteLessonsAsync(
        Guid courseId, IReadOnlyList<ProgramDay> days, List<PlatformCourseLessonEntity> lessons, CancellationToken cancellationToken)
    {
        var byId = lessons.ToDictionary(lesson => lesson.Id);
        var wanted = days.Select(day => day.Id).ToArray();
        // a day's id is its Título's id: one that is already a Título of another training cannot be used here
        var taken = (await db.PlatformCourseLessons.AsNoTracking()
            .Where(lesson => wanted.Contains(lesson.Id) && lesson.CourseId != courseId).Select(lesson => lesson.Id).ToListAsync(cancellationToken)).ToHashSet();

        var kept = new List<PlatformCourseLessonEntity>(days.Count);
        for (var index = 0; index < days.Count; index++)
        {
            var day = days[index];
            if (!byId.TryGetValue(day.Id, out var lesson))
            {
                lesson = new PlatformCourseLessonEntity { Id = taken.Contains(day.Id) ? Guid.NewGuid() : day.Id, CourseId = courseId };
                db.PlatformCourseLessons.Add(lesson);
            }
            var name = day.Title.Trim();
            lesson.Title = name.Length == 0 ? $"Dia {index + 1}" : name.Length > 200 ? name[..200] : name;
            lesson.Position = index;
            lesson.Date = day.Date;
            lesson.Subject = day.Subject;
            kept.Add(lesson);
        }
        db.PlatformCourseLessons.RemoveRange(lessons.Where(lesson => !kept.Contains(lesson)));
        return kept;
    }

    private async Task<HashSet<Guid>> WriteVideosAsync(Guid courseId, IReadOnlyList<ProgramDay> days, List<PlatformCourseLessonEntity> kept,
        List<PlatformCourseVideoLinkEntity> links, CancellationToken cancellationToken)
    {
        var byVideo = links.ToDictionary(link => link.VideoId);
        var placed = new HashSet<Guid>();
        var position = 0;
        for (var index = 0; index < days.Count; index++)
            foreach (var videoId in days[index].VideoIds)
            {
                if (!placed.Add(videoId)) continue;
                if (!byVideo.TryGetValue(videoId, out var link))
                {
                    link = new PlatformCourseVideoLinkEntity { CourseId = courseId, VideoId = videoId };
                    db.PlatformCourseVideoLinks.Add(link);
                }
                link.LessonId = kept[index].Id;
                link.Position = position++;
            }
        db.PlatformCourseVideoLinks.RemoveRange(links.Where(link => !placed.Contains(link.VideoId)));
        // a video new in the training brings the games in the middle it has in the models; one taken out leaves its own
        await TrainingCheckpoints.BringFromModelsAsync(db, courseId, placed.Where(id => !byVideo.ContainsKey(id)).ToArray(), cancellationToken);
        return placed;
    }

    private void WriteGames(Guid courseId, IReadOnlyList<ProgramDay> days, List<PlatformCourseLessonEntity> kept,
        List<PlatformCourseModuleLinkEntity> modules, Dictionary<(Guid LessonId, Guid ModuleId), int> offsets)
    {
        db.PlatformCourseModuleLinks.RemoveRange(modules);
        var start = 0;
        for (var index = 0; index < days.Count; index++)
        {
            var count = days[index].VideoIds.Count;
            var places = days[index].GamePlaces ?? [];
            var order = 0;
            foreach (var moduleId in days[index].GameIds.Distinct())
            {
                var place = places.FirstOrDefault(item => item.GameId == moduleId);
                var at = place is not null ? Math.Clamp(place.AfterVideo, 0, count)
                    : offsets.TryGetValue((kept[index].Id, moduleId), out var offset) ? Math.Min(offset, count) : count;
                db.PlatformCourseModuleLinks.Add(new PlatformCourseModuleLinkEntity
                {
                    Id = Guid.NewGuid(),
                    CourseId = courseId,
                    ModuleId = moduleId,
                    AfterVideoCount = start + at,
                    Order = order++,
                });
            }
            start += count;
        }
    }
}
