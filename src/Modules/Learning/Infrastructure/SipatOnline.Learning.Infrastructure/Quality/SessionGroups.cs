using SipatOnline.Learning.Domain.Quality;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Quality;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The two steps every number of the quality pages starts from: which sessions, and split by what.</summary>
internal static class SessionGroups
{
    public static IQueryable<PlaybackQualitySessionEntity> SessionsOf(this PlatformDbContext db, QualityFilter filter)
    {
        var sessions = db.PlaybackQualitySessions.AsNoTracking()
            .OfCompany(filter.CompanyId).Where(item => item.SipatEventId == filter.TrainingId);
        return filter.Day is { } day ? sessions.Where(item => item.DayPosition == day) : sessions;
    }

    public static IQueryable<SessionGroup<TKey>> TotalsBy<TKey>(
        this IQueryable<PlaybackQualitySessionEntity> sessions, Expression<Func<PlaybackQualitySessionEntity, TKey>> key) =>
        sessions
            .GroupBy(key)
            .Select(group => new SessionGroup<TKey>
            {
                Key = group.Key,
                Totals = new SessionTotals
                {
                    Sessions = group.Count(),
                    NeverStarted = group.Count(item => item.NeverStarted),
                    StalledSessions = group.Count(item => !item.NeverStarted && item.StallCount > 0),
                    StallMilliseconds = group.Sum(item => item.StallMilliseconds),
                    WatchedMilliseconds = group.Sum(item => item.WatchedMilliseconds),
                    AverageStartupMilliseconds = group.Average(item => item.StartupMilliseconds)
                }
            });
}
