using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>Counts the games of a person, and reads only the columns the panel shows of their certificates.</summary>
public sealed class EfParticipantOutcomeReads(PlatformDbContext db) : IParticipantOutcomeReads
{
    public async Task<ParticipantOutcomes> ReadAsync(Guid tenantId, Guid participantId, IReadOnlySet<Guid>? trainings, CancellationToken token)
    {
        var seen = trainings?.ToArray();
        var outcomes = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId && (seen == null ||
                db.LearningTrackRevisions.Any(revision => revision.Id == item.RevisionId &&
                    db.LearningTracks.Any(track => track.Id == revision.TrackId && seen.Contains(track.SipatEventId)))))
            .Select(item => item.Outcome).ToArrayAsync(token);
        var certificates = await db.ParticipationCertificates.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId)
            .Select(item => new OutcomeCertificate(item.Id, item.EventTitle, item.IssuedAt, item.IsDemonstration)).ToArrayAsync(token);
        return new ParticipantOutcomes(outcomes.Count(outcome => outcome == ActivityOutcomes.Completed),
            outcomes.Count(outcome => outcome == ActivityOutcomes.Skipped), certificates);
    }
}
