using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The participation rows of a company, of one training or of one person: one row per assignment, with the counts and
/// the time watched added up in the database. Only the columns the rows show leave it; the watched stretches are summed
/// there, never brought here one progress row at a time.
/// </summary>
internal sealed class ParticipantProgressReport(PlatformDbContext dbContext)
{
    public async Task<IReadOnlyList<LearningParticipantProgress>> ListAsync(
        TenantId tenantId,
        Guid? onlyParticipantId,
        PeopleScope scope,
        Guid? onlySipatEventId,
        CancellationToken cancellationToken)
    {
        var company = tenantId.Value;
        var assignmentQuery = dbContext.LearningAssignments.AsNoTracking().OfCompany(company)
            .Where(assignment => assignment.RevokedAt == null);
        if (onlyParticipantId is Guid only)
        {
            assignmentQuery = assignmentQuery.Where(assignment => assignment.ParticipantId == only);
        }

        if (onlySipatEventId is Guid training)
        {
            assignmentQuery = assignmentQuery.Where(assignment => dbContext.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == training));
        }

        if (!scope.IsEveryone)
        {
            // the filter runs in the database, so the others never leave it
            var within = dbContext.Users.OfCompany(company).Within(scope).Select(user => user.Id);
            assignmentQuery = assignmentQuery.Where(assignment => within.Contains(assignment.ParticipantId));
        }

        var assignments = await assignmentQuery
            .Select(assignment => new { assignment.ParticipantId, assignment.TrackId, assignment.AssignedAt })
            .ToListAsync(cancellationToken);
        if (assignments.Count == 0)
        {
            return [];
        }

        var participantIds = assignments.Select(assignment => assignment.ParticipantId).Distinct().ToArray();
        var trackIds = assignments.Select(assignment => assignment.TrackId).Distinct().ToArray();
        // only the two columns the rows show, not the whole account (hash, stamps)
        var users = await dbContext.Users.AsNoTracking()
            .OfCompany(company).Where(user => participantIds.Contains(user.Id))
            .Select(user => new { user.Id, user.EmployeeIdentifier, user.DisplayName })
            .ToDictionaryAsync(user => user.Id, cancellationToken);
        var tracks = await dbContext.LearningTracks.AsNoTracking()
            .OfCompany(company).Where(track => trackIds.Contains(track.Id))
            .Select(track => new { track.Id, track.Title, track.SipatEventId, track.CurrentRevisionId, track.DayPosition, track.OpensOn })
            .ToDictionaryAsync(track => track.Id, cancellationToken);
        // the training of each row, for the pages that pick one among what people actually have
        var rowSipatIds = tracks.Values.Select(track => track.SipatEventId).Distinct().ToArray();
        var rowSipats = await dbContext.SipatEvents.AsNoTracking()
            .OfCompany(company).Where(item => rowSipatIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Title, item.StartsAt, item.EndsAt, item.Status })
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var revisionIds = tracks.Values
            .Where(track => track.CurrentRevisionId is not null)
            .Select(track => track.CurrentRevisionId!.Value)
            .Distinct()
            .ToArray();
        if (revisionIds.Length == 0)
        {
            return [];
        }

        var publishedRevisionIds = await dbContext.LearningTrackRevisions.AsNoTracking()
            .OfCompany(company)
            .Where(revision => revisionIds.Contains(revision.Id) &&
                revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .Select(revision => revision.Id)
            .ToArrayAsync(cancellationToken);
        // extras are left out of every number: only house lessons and their progress count
        var lessonsByRevision = await dbContext.LearningLessons.AsNoTracking()
            .OfCompany(company).Where(lesson => publishedRevisionIds.Contains(lesson.RevisionId) && !lesson.IsBonus)
            .GroupBy(lesson => lesson.RevisionId)
            .Select(group => new { RevisionId = group.Key, Count = group.Count(), Duration = group.Sum(lesson => lesson.DurationMilliseconds) })
            .ToDictionaryAsync(item => item.RevisionId, cancellationToken);
        var progress = (await ProgressTotalsAsync(
                company,
                publishedRevisionIds,
                // the whole company needs no list of people: its own rows are already the ones asked for
                onlyParticipantId is null && scope.IsEveryone ? null : participantIds,
                cancellationToken))
            .ToDictionary(item => (item.ParticipantId, item.RevisionId));
        var rows = new List<LearningParticipantProgress>(assignments.Count);

        foreach (var assignment in assignments)
        {
            if (!users.TryGetValue(assignment.ParticipantId, out var user) ||
                !tracks.TryGetValue(assignment.TrackId, out var track) ||
                track.CurrentRevisionId is not Guid revisionId ||
                !lessonsByRevision.TryGetValue(revisionId, out var revisionLessons) ||
                revisionLessons.Count == 0)
            {
                continue;
            }

            progress.TryGetValue((assignment.ParticipantId, revisionId), out var totals);
            var completedLessonCount = totals?.Completed ?? 0;
            var watchedDuration = totals?.Watched ?? 0;
            var isCompleted = completedLessonCount == revisionLessons.Count;
            rows.Add(new LearningParticipantProgress(
                assignment.ParticipantId,
                user.EmployeeIdentifier,
                user.DisplayName,
                assignment.TrackId,
                track.Title,
                assignment.AssignedAt,
                revisionLessons.Count,
                completedLessonCount,
                isCompleted
                    ? 100
                    : revisionLessons.Duration == 0 ? 0 : Math.Min(99, (int)(watchedDuration * 100m / revisionLessons.Duration)),
                isCompleted,
                watchedDuration,
                isCompleted ? totals?.LastCompletedAt : null,
                totals?.LastAccessedAt,
                track.SipatEventId,
                rowSipats.TryGetValue(track.SipatEventId, out var rowSipat) ? rowSipat.Title : null,
                rowSipat?.StartsAt,
                rowSipat?.EndsAt,
                rowSipat?.Status.ToString(),
                track.DayPosition,
                track.OpensOn));
        }

        return rows
            .OrderBy(item => item.DisplayName)
            .ThenBy(item => item.TrackTitle)
            .ToArray();
    }

    /// <summary>
    /// One line per person and revision: lessons done, time watched (the length of every stretch kept in the row),
    /// last access and last completion. Extras and lessons of other revisions do not count.
    /// </summary>
    private Task<List<ProgressTotals>> ProgressTotalsAsync(
        Guid company,
        Guid[] revisionIds,
        Guid[]? onlyParticipantIds,
        CancellationToken cancellationToken)
    {
        var everyone = onlyParticipantIds is null;
        var participantIds = onlyParticipantIds ?? [];
        return dbContext.Database.SqlQuery<ProgressTotals>($"""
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
            """).ToListAsync(cancellationToken);
    }

    private sealed class ProgressTotals
    {
        public Guid ParticipantId { get; init; }

        public Guid RevisionId { get; init; }

        public int Completed { get; init; }

        public long Watched { get; init; }

        public DateTimeOffset? LastCompletedAt { get; init; }

        public DateTimeOffset? LastAccessedAt { get; init; }
    }
}
