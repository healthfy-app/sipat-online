using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Who holds the days of a company's live trainings: people who arrive later are caught up, and people who leave the
/// audience of a training lose it unless they already started it.
/// </summary>
public sealed class AssignmentDelivery(IDistributionPeople placed, IMissingDays missing, IAssignedDays days) : IDayAssignments
{
    /// <summary>
    /// Gives the active participants of a company (or one of them) the days of the trainings that are live and are for
    /// them, where they do not have them yet. Days are delivered when a training is published, so people who arrive later
    /// — a new hire, an import after the publication — are caught up here. A day taken away on purpose (revoked) is not
    /// given back.
    /// </summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, Guid? onlyParticipantId, CancellationToken token) =>
        (await missing.GiveAsync(tenantId, onlyParticipantId is Guid one ? [one] : null, null, token)).Count;

    /// <summary>The same, for the people just created (an import): only they are looked at.</summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        participantIds.Count == 0 ? 0 : (await missing.GiveAsync(tenantId, participantIds, null, token)).Count;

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
        var added = await missing.GiveAsync(tenantId, ids, null, token);
        var audiences = await placed.AudiencesAsync(tenantId, tracks.Select(track => track.SipatId).Distinct().ToArray(), token);
        var current = (await days.PlacesAsync(tenantId, ids, token)).ToDictionary(person => person.Id);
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

        var added = await missing.GiveAsync(tenantId, null, sipatId, token);
        var audience = (await placed.AudiencesAsync(tenantId, [sipatId], token))[sipatId];
        var people = await days.PlacesAsync(tenantId, null, token);
        var leaving = AudienceLeaving.AfterAudienceChange(people, sipatId, before, audience);
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>
    /// Takes a training away from the people who left its audience and never opened it. With progress on any of its days,
    /// the person keeps all of them.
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
            var started = await days.StartedAsync(tenantId, trackIds, personIds, token);
            var untouched = personIds.Except(started).ToArray();
            if (untouched.Length == 0) continue;
            removed += await days.RemoveAsync(tenantId, trackIds, untouched, token);
        }

        return removed;
    }
}
