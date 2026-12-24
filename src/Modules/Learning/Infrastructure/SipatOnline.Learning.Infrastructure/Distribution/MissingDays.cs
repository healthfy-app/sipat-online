using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>
/// The days of the live trainings that active participants should have and do not, found in one query and written in one
/// statement. A day taken away on purpose (revoked) counts as had. Two requests for the same person at once cannot both
/// write it: the second insert of a day finds the unique index and does nothing.
/// </summary>
public sealed class MissingDays(PlatformDbContext db, TimeProvider clock) : ILateDays, IMissingDays
{
    /// <summary>The safety net of the participant's home: what they should have and do not, given now.</summary>
    public async Task GiveAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        await GiveAsync(tenantId.Value, [participantId], null, cancellationToken);

    /// <summary>Gives the people given (or everyone) each live day for them that they lack; returns the days written.</summary>
    public async Task<IReadOnlyList<LiveTrack>> GiveAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId,
        CancellationToken token)
    {
        var missing = await Missing(tenantId, participantIds, onlySipatId).ToListAsync(token);
        if (missing.Count == 0) return [];

        var ids = missing.Select(_ => Guid.NewGuid()).ToArray();
        var tracks = missing.Select(item => item.TrackId).ToArray();
        var people = missing.Select(item => item.ParticipantId).ToArray();
        var now = clock.GetUtcNow();
        var written = await db.Database.SqlQuery<Guid>($"""
            INSERT INTO learning."LearningAssignments" ("Id","TenantId","TrackId","ParticipantId","AssignedAt","RevokedAt")
            SELECT item.id, {tenantId}, item.track, item.person, {now}, NULL
            FROM unnest({ids}, {tracks}, {people}) AS item(id, track, person)
            ON CONFLICT ("TenantId","ParticipantId","TrackId") WHERE "RevokedAt" IS NULL DO NOTHING
            RETURNING "TrackId" AS "Value"
            """).ToListAsync(token);
        var byTrack = missing.DistinctBy(item => item.TrackId)
            .ToDictionary(item => item.TrackId, item => new LiveTrack(item.TrackId, item.SipatId, item.SipatTitle));
        return written.Select(trackId => byTrack[trackId]).ToArray();
    }

    /// <summary>
    /// Every (day, person) pair still to give: a day of a published training that has not ended, an active participant of
    /// the company in its audience (no group is everyone), and no assignment of that day for that person, revoked or not.
    /// </summary>
    private IQueryable<MissingDay> Missing(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId)
    {
        var now = clock.GetUtcNow();
        var people = Participants(tenantId, participantIds);
        var targets = db.SipatEventTargets.AsNoTracking().OfCompany(tenantId);
        return
            from track in db.LearningTracks.AsNoTracking()
            join sipat in db.SipatEvents.AsNoTracking() on track.SipatEventId equals sipat.Id
            where track.TenantId == tenantId && sipat.TenantId == tenantId && sipat.Status == SipatEventStatus.Published && sipat.EndsAt > now
                && (onlySipatId == null || sipat.Id == onlySipatId)
            from user in people
            where !targets.Any(target => target.SipatEventId == sipat.Id)
                || targets.Any(target => target.SipatEventId == sipat.Id
                    && (target.UnitId == null || target.UnitId == user.UnitId)
                    && (target.SectorId == null || target.SectorId == user.SectorId))
            where !db.LearningAssignments.Any(assignment =>
                assignment.TenantId == tenantId && assignment.TrackId == track.Id && assignment.ParticipantId == user.Id)
            select new MissingDay(track.Id, sipat.Id, sipat.Title, user.Id);
    }

    /// <summary>The active participants of the company, all of them or only the ones given.</summary>
    private IQueryable<PlatformIdentityUser> Participants(Guid tenantId, IReadOnlyCollection<Guid>? participantIds)
    {
        var role = PlatformRoles.Participant.ToUpperInvariant();
        var people = db.Users.AsNoTracking().OfCompany(tenantId).Where(user => user.IsActive && db.UserRoles.Any(link =>
            link.UserId == user.Id && db.Roles.Any(item => item.Id == link.RoleId && item.NormalizedName == role)));
        if (participantIds is null) return people;

        var only = participantIds.Distinct().ToArray();
        return people.Where(user => only.Contains(user.Id));
    }
}
