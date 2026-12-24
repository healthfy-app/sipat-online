using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Who holds the days of a company's live trainings: people who arrive later are caught up, and people who leave the
/// audience of a training lose it unless they already started it.
/// </summary>
public sealed class AssignmentDelivery(IDistributionPeople placed, IMissingDays missing, IAssignedDays days, IApplicationUnitOfWork unitOfWork)
    : IDayAssignments
{
    /// <summary>
    /// Gives these people the days of the trainings that are live and are for them, where they do not have them yet. Days
    /// are delivered when a training is published, so people who arrive later — a new hire, an import after the
    /// publication — are caught up here. A day taken away on purpose (revoked) is not given back.
    /// </summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        participantIds.Count == 0 ? 0 : (await missing.GiveAsync(tenantId, participantIds, null, token)).Count;

    public async Task<int> CatchUpAsync(Guid tenantId, CancellationToken token) => (await missing.GiveAsync(tenantId, null, null, token)).Count;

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

        // taken before given, here and below: what is taken waits for the days' turn, and nobody waits for a turn holding
        // the rows of a day just given, which the deletion of its training would be waiting for
        var ids = people.Select(person => person.ParticipantId).Distinct().ToArray();
        var audiences = await placed.AudiencesAsync(tenantId, tracks.Select(track => track.SipatId).Distinct().ToArray(), token);
        var current = (await days.PlacesAsync(tenantId, ids, token)).ToDictionary(person => person.Id);
        var leaving = AudienceLeaving.AfterMoves(
            people.Select(person => (person.ParticipantId, person.UnitId, person.SectorId)), current, audiences);
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        var added = await missing.GiveAsync(tenantId, ids, null, token);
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

        var audience = (await placed.AudiencesAsync(tenantId, [sipatId], token))[sipatId];
        var people = await days.PlacesAsync(tenantId, null, token);
        var leaving = AudienceLeaving.AfterAudienceChange(people, sipatId, before, audience);
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        var added = await missing.GiveAsync(tenantId, null, sipatId, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>
    /// Takes a training away from the people who left its audience and never opened it. Who watched or played something in
    /// any of its days keeps all of them, even the one doing it at this very moment: either they are waited for, or their
    /// page is told that the day changed.
    /// </summary>
    private async Task<int> RemoveUntouchedAsync(Guid tenantId, IReadOnlyCollection<(Guid ParticipantId, Guid SipatId)> leaving,
        IReadOnlyList<LiveTrack> tracks, CancellationToken token)
    {
        var daysOf = tracks.ToLookup(track => track.SipatId, track => track.TrackId);
        var trainings = leaving.Where(item => daysOf.Contains(item.SipatId)).GroupBy(item => item.SipatId, item => item.ParticipantId).ToArray();
        if (trainings.Length == 0) return 0;

        var removed = 0;
        await using var transaction = await unitOfWork.BeginTransactionAsync(token);
        await days.HoldAsync([.. trainings.SelectMany(training => daysOf[training.Key])], token);
        foreach (var training in trainings)
        {
            var (trackIds, personIds) = (daysOf[training.Key].ToArray(), training.Distinct().ToArray());
            var untouched = personIds.Except(await days.StartedAsync(tenantId, trackIds, personIds, token)).ToArray();
            if (untouched.Length > 0) removed += await days.RemoveAsync(tenantId, trackIds, untouched, token);
        }

        await transaction.CommitAsync(token);
        return removed;
    }
}
