using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>Reads the games of a person beside the day each was in, and only the columns the panel shows of their certificates.</summary>
public sealed class EfParticipantOutcomeReads(PlatformDbContext db) : IParticipantOutcomeReads
{
    public async Task<ParticipantOutcomes> ReadAsync(Guid tenantId, Guid participantId, IReadOnlySet<Guid>? trainings, CancellationToken token)
    {
        var seen = trainings?.ToArray();
        var games = await (
            from item in db.LearningActivityOutcomes.AsNoTracking().OfCompany(tenantId).Where(item => item.ParticipantId == participantId)
            join revision in db.LearningTrackRevisions.OfCompany(tenantId) on item.RevisionId equals revision.Id
            join track in db.LearningTracks.OfCompany(tenantId).Where(track => seen == null || seen.Contains(track.SipatEventId)) on revision.TrackId equals track.Id
            orderby item.RecordedAt descending
            select new OutcomeGame(track.Id, db.GameModules.Where(game => game.Id == item.GameModuleId).Select(game => game.Title).FirstOrDefault(),
                item.Outcome, item.Stars, item.Score, item.RecordedAt)).ToArrayAsync(token);
        var certificates = await db.ParticipationCertificates.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId)
            .Select(item => new OutcomeCertificate(item.Id, item.EventTitle, item.IssuedAt, item.IsDemonstration)).ToArrayAsync(token);
        return new ParticipantOutcomes(games, certificates);
    }
}
