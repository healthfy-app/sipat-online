using System.Globalization;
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

/// <summary>
/// Reads the quality dashboard. Every number is added up by PostgreSQL; only the groups come back,
/// never the session rows.
/// </summary>
public sealed class EfPlaybackQualityDashboardStore(PlatformDbContext db) : IPlaybackQualityDashboardStore
{
    public async Task<QualityCompany?> FindCompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.Companies().AsNoTracking()
            .Where(item => item.Id == companyId)
            .Select(item => new { item.Id, item.Name, item.Key })
            .FirstOrDefaultAsync(cancellationToken);
        if (company is null) return null;

        var trainings = await db.SipatEvents.AsNoTracking()
            .OfCompany(companyId)
            .OrderByDescending(item => item.StartsAt)
            .Select(item => new QualityTraining(item.Id, item.Title, item.StartsAt,
                db.PlaybackQualitySessions.Any(session => session.TenantId == companyId && session.SipatEventId == item.Id)))
            .ToListAsync(cancellationToken);
        return new QualityCompany(company.Id, company.Name, company.Key, trainings);
    }

    public async Task<QualityTotals> TotalsAsync(QualityFilter filter, CancellationToken cancellationToken) =>
        (await db.SessionsOf(filter).TotalsBy(_ => 1).FirstOrDefaultAsync(cancellationToken))?.Totals.ToTotals() ?? QualityTotals.None;

    /// <summary>The hour is the viewer's local hour: the UTC start plus the offset the browser reported.</summary>
    public async Task<IReadOnlyList<HourBucket>> ByHourAsync(QualityFilter filter, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<HourRow>($"""
            SELECT CAST(EXTRACT(HOUR FROM ("StartedAt" AT TIME ZONE 'UTC') + "TimezoneOffsetMinutes" * INTERVAL '1 minute') AS integer) AS "Hour",
                   CAST(COUNT(*) AS integer) AS "Sessions",
                   CAST(COUNT(*) FILTER (WHERE NOT "NeverStarted" AND "StallCount" > 0) AS integer) AS "StalledSessions"
            FROM learning."PlaybackQualitySessions"
            WHERE "TenantId" = {filter.CompanyId} AND "SipatEventId" = {filter.TrainingId}
              AND ({filter.Day}::integer IS NULL OR "DayPosition" = {filter.Day}::integer)
            GROUP BY 1
            """).ToListAsync(cancellationToken))
            .Select(row => new HourBucket(row.Hour, row.Sessions, row.StalledSessions)).ToArray();

    public Task<IReadOnlyList<QualityBucket>> ByAsync(QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken)
    {
        var sessions = db.SessionsOf(filter);
        return dimension switch
        {
            QualityDimension.Connection => BiggestFirstAsync(sessions.TotalsBy<string?>(item => (item.ConnectionType ?? "unknown").ToLower()), cancellationToken),
            QualityDimension.Device => BiggestFirstAsync(sessions.TotalsBy<string?>(item => item.Device.ToLower()), cancellationToken),
            QualityDimension.Quality => BiggestFirstAsync(sessions.TotalsBy<string?>(item => item.Quality), cancellationToken),
            QualityDimension.Delivery => BiggestFirstAsync(sessions.TotalsBy(item => item.Delivery), cancellationToken),
            QualityDimension.Day => ByDayAsync(sessions, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, null)
        };
    }

    public async Task<IReadOnlyList<int>> DaysAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken) =>
        await db.SessionsOf(new QualityFilter(companyId, trainingId, null)).Where(item => item.DayPosition != null)
            .Select(item => item.DayPosition!.Value)
            .Distinct()
            .OrderBy(item => item)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
        DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken)
    {
        var companies = await db.Tenants.Companies().AsNoTracking()
            .Where(company => db.SipatEvents.Any(sipat =>
                sipat.TenantId == company.Id && sipat.StartsAt < toExclusive && sipat.EndsAt >= from))
            .OrderBy(company => company.Name)
            .Select(company => new { company.Id, company.Name })
            .ToListAsync(cancellationToken);
        var ids = companies.Select(item => item.Id).ToArray();

        var played = await db.PlaybackQualitySessions.AsNoTracking()
            .Where(item => ids.Contains(item.TenantId) && item.StartedAt >= from && item.StartedAt < toExclusive)
            .TotalsBy(item => item.TenantId)
            .ToDictionaryAsync(item => item.Key, item => item.Totals.ToTotals(), cancellationToken);

        return companies
            .Select(item => new CompanyQualityTotals(item.Id, item.Name, played.GetValueOrDefault(item.Id) ?? QualityTotals.None))
            .ToArray();
    }

    private static async Task<IReadOnlyList<QualityBucket>> BiggestFirstAsync(
        IQueryable<SessionGroup<string?>> groups, CancellationToken cancellationToken) =>
        (await groups.OrderByDescending(item => item.Totals.Sessions).ToListAsync(cancellationToken))
            .Select(item => new QualityBucket(item.Key, item.Totals.ToTotals())).ToArray();

    private static async Task<IReadOnlyList<QualityBucket>> ByDayAsync(
        IQueryable<PlaybackQualitySessionEntity> sessions, CancellationToken cancellationToken) =>
        (await sessions.TotalsBy(item => item.DayPosition).OrderBy(item => item.Key).ToListAsync(cancellationToken))
            .Select(item => new QualityBucket(item.Key?.ToString(CultureInfo.InvariantCulture), item.Totals.ToTotals())).ToArray();

    private sealed class HourRow
    {
        public int Hour { get; set; }

        public int Sessions { get; set; }

        public int StalledSessions { get; set; }
    }
}
