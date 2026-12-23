using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The sessions of a training grouped by video and by person in PostgreSQL, and the names of the few shown.</summary>
public sealed class EfWorstPlaybackStore(PlatformDbContext db) : IWorstPlaybackStore
{
    public async Task<IReadOnlyList<QualityGroup>> VideosAsync(QualityFilter filter, int minimumSessions, CancellationToken cancellationToken) =>
        (await db.SessionsOf(filter).TotalsBy(item => item.VideoId ?? item.LessonId)
                .Where(item => item.Totals.Sessions >= minimumSessions)
                .ToListAsync(cancellationToken))
            .Select(item => new QualityGroup(item.Key, item.Totals.ToTotals())).ToArray();

    public async Task<IReadOnlyList<QualityGroup>> PeopleAsync(QualityFilter filter, double stalledShare, CancellationToken cancellationToken) =>
        (await db.SessionsOf(filter).TotalsBy(item => item.ParticipantId)
                .Where(item => item.Totals.NeverStarted > 0
                    || item.Totals.StallMilliseconds > stalledShare * (item.Totals.WatchedMilliseconds + item.Totals.StallMilliseconds))
                .ToListAsync(cancellationToken))
            .Select(item => new QualityGroup(item.Key, item.Totals.ToTotals())).ToArray();

    public async Task<IReadOnlyDictionary<Guid, PlayedTitle>> TitlesAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken)
    {
        var ids = videoIds.ToArray();
        var titles = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => ids.Contains(video.Id))
            .ToDictionaryAsync(video => video.Id, video => new PlayedTitle(video.Title, true), cancellationToken);
        var lessons = await db.LearningLessons.AsNoTracking()
            .Where(lesson => ids.Contains(lesson.Id) && !lesson.IsBonus)
            .Select(lesson => new { lesson.Id, lesson.Title })
            .ToListAsync(cancellationToken);
        foreach (var lesson in lessons) titles.TryAdd(lesson.Id, new PlayedTitle(lesson.Title, false));
        return titles;
    }

    public async Task<IReadOnlyDictionary<Guid, ViewerName>> NamesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken)
    {
        var ids = personIds.ToArray();
        return await db.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.EmployeeIdentifier })
            .ToDictionaryAsync(user => user.Id, user => new ViewerName(user.DisplayName, user.EmployeeIdentifier), cancellationToken);
    }
}
