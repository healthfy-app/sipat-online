using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>
/// The participation rows of a company, of one training or of one person: one row per assignment, with the counts and
/// the time watched added up in the database. Only the columns the rows show leave it; the watched stretches are summed
/// there, never brought here one progress row at a time.
/// </summary>
public sealed class EfParticipationReads(PlatformDbContext db) : IParticipationReads
{
    public Task<IReadOnlyList<LearningParticipantProgress>> OfCompanyAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken) =>
        RowsAsync(tenantId.Value, Within(tenantId.Value, scope), everyone: scope.IsEveryone, cancellationToken);

    public Task<IReadOnlyList<LearningParticipantProgress>> OfTrainingAsync(
        TenantId tenantId, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken) =>
        RowsAsync(tenantId.Value, Within(tenantId.Value, scope).Where(assignment =>
            db.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == sipatEventId)), everyone: scope.IsEveryone, cancellationToken);

    public Task<IReadOnlyList<LearningParticipantProgress>> OfPersonAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        RowsAsync(tenantId.Value, Given(tenantId.Value).Where(assignment => assignment.ParticipantId == participantId), everyone: false, cancellationToken);

    private IQueryable<LearningAssignmentEntity> Given(Guid company) =>
        db.LearningAssignments.AsNoTracking().OfCompany(company).Where(assignment => assignment.RevokedAt == null);

    private IQueryable<LearningAssignmentEntity> Within(Guid company, PeopleScope scope)
    {
        if (scope.IsEveryone) return Given(company);
        // the filter runs in the database, so the others never leave it
        var within = db.Users.OfCompany(company).Within(scope).Select(user => user.Id);
        return Given(company).Where(assignment => within.Contains(assignment.ParticipantId));
    }

    private async Task<IReadOnlyList<LearningParticipantProgress>> RowsAsync(
        Guid company, IQueryable<LearningAssignmentEntity> given, bool everyone, CancellationToken token)
    {
        var assignments = await given
            .Select(assignment => new ParticipationRows.Assignment(assignment.ParticipantId, assignment.TrackId, assignment.AssignedAt))
            .ToListAsync(token);
        if (assignments.Count == 0) return [];

        var tracks = await TracksAsync(company, assignments.Select(assignment => assignment.TrackId).Distinct().ToArray(), token);
        var revisionIds = tracks.Values.Select(track => track.CurrentRevisionId).OfType<Guid>().Distinct().ToArray();
        if (revisionIds.Length == 0) return [];

        var published = await PublishedAsync(company, revisionIds, token);
        var participantIds = assignments.Select(assignment => assignment.ParticipantId).Distinct().ToArray();
        return new ParticipationRows
        {
            Tracks = tracks,
            Lessons = await LessonsAsync(company, published, token),
            People = await PeopleAsync(company, participantIds, token),
            Trainings = await TrainingsAsync(company, tracks.Values.Select(track => track.SipatEventId).Distinct().ToArray(), token),
            // the whole company needs no list of people: its own rows are already the ones asked for
            Watched = await TotalsAsync(company, published, everyone ? null : participantIds, token)
        }.Of(assignments);
    }

    private Task<Dictionary<Guid, ParticipationRows.Track>> TracksAsync(Guid company, Guid[] trackIds, CancellationToken token) =>
        db.LearningTracks.AsNoTracking().OfCompany(company).Where(track => trackIds.Contains(track.Id))
            .Select(track => new ParticipationRows.Track(
                track.Id, track.Title, track.SipatEventId, track.CurrentRevisionId, track.DayPosition, track.OpensOn))
            .ToDictionaryAsync(track => track.Id, token);

    private Task<Guid[]> PublishedAsync(Guid company, Guid[] revisionIds, CancellationToken token) =>
        db.LearningTrackRevisions.AsNoTracking().OfCompany(company)
            .Where(revision => revisionIds.Contains(revision.Id) && revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .Select(revision => revision.Id).ToArrayAsync(token);

    /// <summary>The extras are left out of every number: only house lessons and their progress count.</summary>
    private Task<Dictionary<Guid, ParticipationRows.CountedLessons>> LessonsAsync(Guid company, Guid[] published, CancellationToken token) =>
        db.LearningLessons.AsNoTracking().OfCompany(company)
            .Where(lesson => published.Contains(lesson.RevisionId) && !lesson.IsBonus)
            .GroupBy(lesson => lesson.RevisionId)
            .Select(group => new ParticipationRows.CountedLessons
            {
                RevisionId = group.Key,
                Count = group.Count(),
                Duration = group.Sum(lesson => lesson.DurationMilliseconds)
            })
            .ToDictionaryAsync(item => item.RevisionId, token);

    /// <summary>Only the two columns the rows show, not the whole account (hash, stamps).</summary>
    private Task<Dictionary<Guid, ParticipationRows.Person>> PeopleAsync(Guid company, Guid[] participantIds, CancellationToken token) =>
        db.Users.AsNoTracking().OfCompany(company).Where(user => participantIds.Contains(user.Id))
            .Select(user => new ParticipationRows.Person(user.Id, user.EmployeeIdentifier, user.DisplayName))
            .ToDictionaryAsync(user => user.Id, token);

    /// <summary>The training of each row, for the pages that pick one among what people actually have.</summary>
    private Task<Dictionary<Guid, ParticipationRows.Training>> TrainingsAsync(Guid company, Guid[] trainingIds, CancellationToken token) =>
        db.SipatEvents.AsNoTracking().OfCompany(company).Where(training => trainingIds.Contains(training.Id))
            .Select(training => new ParticipationRows.Training(training.Id, training.Title, training.StartsAt, training.EndsAt, training.Status))
            .ToDictionaryAsync(training => training.Id, token);

    /// <summary>
    /// One line per person and revision: lessons done, time watched (the length of every stretch kept in the row),
    /// last access and last completion. Extras and lessons of other revisions do not count.
    /// </summary>
    private async Task<Dictionary<(Guid ParticipantId, Guid RevisionId), WatchedTotals>> TotalsAsync(
        Guid company, Guid[] revisionIds, Guid[]? onlyParticipantIds, CancellationToken token)
    {
        var everyone = onlyParticipantIds is null;
        var participantIds = onlyParticipantIds ?? [];
        var totals = await db.Database.SqlQuery<WatchedTotals>($"""
            SELECT p."ParticipantId" AS "ParticipantId", p."RevisionId" AS "RevisionId",
                   CAST(COUNT(p."CompletedAt") AS integer) AS "Completed",
                   CAST(COALESCE(SUM(watched.ms), 0) AS bigint) AS "Watched",
                   MAX(p."CompletedAt") AS "LastCompletedAt",
                   MAX(p."LastAccessedAt") AS "LastAccessedAt"
            FROM learning."LearningProgress" p
            JOIN learning."LearningLessons" l
              ON l."Id" = p."LessonId" AND l."TenantId" = p."TenantId" AND NOT l."IsBonus" AND l."RevisionId" = ANY({revisionIds})
            CROSS JOIN LATERAL (
                SELECT SUM((r->>'EndMilliseconds')::bigint - (r->>'StartMilliseconds')::bigint) AS ms
                FROM jsonb_array_elements(p."WatchedRangesJson"::jsonb) AS r) watched
            WHERE p."TenantId" = {company} AND p."RevisionId" = ANY({revisionIds})
              AND ({everyone} OR p."ParticipantId" = ANY({participantIds}))
            GROUP BY p."ParticipantId", p."RevisionId"
            """).ToListAsync(token);
        return totals.ToDictionary(item => (item.ParticipantId, item.RevisionId));
    }
}
