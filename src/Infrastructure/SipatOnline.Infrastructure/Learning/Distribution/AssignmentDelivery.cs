using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Infrastructure.Learning;

public sealed class AssignmentDelivery(PlatformDbContext db, DistributionPeople placed, MissingDays missing) : IDayAssignments
{
    /// <summary>
    /// Gives the active participants of a company (or one of them) the days of the trainings that are live and are for
    /// them, where they do not have them yet. Days are delivered when a training is published, so people who arrive later
    /// — a new hire, an import after the publication — are caught up here. A day taken away on purpose (revoked) is not
    /// given back.
    /// </summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, Guid? onlyParticipantId, CancellationToken token) =>
        (await DeliverAsync(tenantId, onlyParticipantId is Guid one ? [one] : null, null, token)).Count;

    /// <summary>The same, for the people just created (an import): only they are looked at.</summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        participantIds.Count == 0 ? 0 : (await DeliverAsync(tenantId, participantIds, null, token)).Count;

    public Task<int> CatchUpAsync(Guid tenantId, CancellationToken token) => EnsureAssignmentsAsync(tenantId, onlyParticipantId: null, token);

    /// <summary>
    /// People changed unit or sector: they get the live trainings of where they are now, and lose the ones they only had
    /// for being where they were, unless they already started them (then they keep every day). A training handed to
    /// someone who was never in its audience is not touched.
    /// </summary>
    public async Task<AssignmentSync> PlacementChangedAsync(Guid tenantId, IReadOnlyCollection<PlacementBefore> people, CancellationToken token)
    {
        if (people.Count == 0) return AssignmentSync.Nothing;
        var tracks = await placed.LiveTracksAsync(tenantId, null, token);
        if (tracks.Count == 0) return AssignmentSync.Nothing;

        var ids = people.Select(person => person.ParticipantId).Distinct().ToArray();
        var added = await DeliverAsync(tenantId, ids, null, token);
        var audiences = await placed.AudiencesAsync(tenantId, tracks.Select(track => track.SipatId).Distinct().ToArray(), token);
        var current = await db.Users.AsNoTracking().OfCompany(tenantId).Where(user => ids.Contains(user.Id))
            .Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId))
            .ToDictionaryAsync(user => user.Id, token);
        var leaving = AudienceLeaving.AfterMoves(
            people.Select(person => (person.ParticipantId, person.UnitId, person.SectorId)), current, audiences);
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>
    /// A training changed who it is for. If it is live, the people it now includes get its days, and the ones it no
    /// longer includes lose them, unless they already started it.
    /// </summary>
    public async Task<AssignmentSync> AudienceChangedAsync(Guid tenantId, Guid sipatId, TrainingAudience before, CancellationToken token)
    {
        var tracks = await placed.LiveTracksAsync(tenantId, sipatId, token);
        if (tracks.Count == 0) return AssignmentSync.Nothing;

        var added = await DeliverAsync(tenantId, null, sipatId, token);
        var audience = (await placed.AudiencesAsync(tenantId, [sipatId], token))[sipatId];
        var people = await db.Users.AsNoTracking().OfCompany(tenantId)
            .Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);
        var leaving = AudienceLeaving.AfterAudienceChange(people, sipatId, before, audience);
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>Adds, for the people given (or everyone), each live day that is for them and that they do not have.</summary>
    private Task<IReadOnlyList<LiveTrack>> DeliverAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId, CancellationToken token) =>
        missing.GiveAsync(tenantId, participantIds, onlySipatId, token);

    /// <summary>
    /// Takes a training away from the people who left its audience and never opened it. With progress on any of its days,
    /// the person keeps all of them. The days are deleted, not revoked, so someone who comes back gets them again.
    /// </summary>
    private async Task<int> RemoveUntouchedAsync(Guid tenantId, IReadOnlyCollection<(Guid ParticipantId, Guid SipatId)> leaving,
        IReadOnlyList<LiveTrack> tracks, CancellationToken token)
    {
        var removed = 0;
        foreach (var group in leaving.GroupBy(item => item.SipatId))
        {
            var trackIds = tracks.Where(track => track.SipatId == group.Key).Select(track => track.TrackId).ToArray();
            if (trackIds.Length == 0) continue;
            var personIds = group.Select(item => item.ParticipantId).Distinct().ToArray();
            var started = await db.LearningProgress.AsNoTracking()
                .OfCompany(tenantId).Where(item => trackIds.Contains(item.TrackId) && personIds.Contains(item.ParticipantId))
                .Select(item => item.ParticipantId).Distinct().ToListAsync(token);
            var untouched = personIds.Except(started).ToArray();
            if (untouched.Length == 0) continue;
            removed += await db.LearningAssignments
                .OfCompany(tenantId).Where(item => trackIds.Contains(item.TrackId) && untouched.Contains(item.ParticipantId) && item.RevokedAt == null)
                .ExecuteDeleteAsync(token);
        }

        return removed;
    }
}
