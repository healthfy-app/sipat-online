using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>The days given to a participant.</summary>
public sealed class EfDeliveredDays(PlatformDbContext db, DayReading reading) : IDeliveredDays
{
    public Task<IReadOnlyList<DeliveredDay>> ListAsync(
        TenantId tenantId, Guid participantId, TrainingFreeze freeze, CancellationToken cancellationToken) =>
        ReadAsync(tenantId, participantId, Given(tenantId.Value, participantId).StillRunning(db, freeze), cancellationToken);

    public async Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken)
    {
        var given = Given(tenantId.Value, participantId).Where(assignment => assignment.TrackId == trackId);
        return (await ReadAsync(tenantId, participantId, given, cancellationToken)).FirstOrDefault();
    }

    public Task<DeliveredDayTraining?> FindTrainingAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken)
    {
        // on the terms of the whole reading (DayReading): only a published revision, and of the day itself, is shown
        var company = tenantId.Value;
        return (
                from assignment in Given(company, participantId)
                join track in db.LearningTracks.AsNoTracking().OfCompany(company) on assignment.TrackId equals track.Id
                join revision in db.LearningTrackRevisions.AsNoTracking().OfCompany(company) on track.CurrentRevisionId equals (Guid?)revision.Id
                join training in db.SipatEvents.AsNoTracking().OfCompany(company) on track.SipatEventId equals training.Id into trainings
                from training in trainings.DefaultIfEmpty()
                where track.Id == trackId && revision.TrackId == trackId && revision.Status == nameof(LearningTrackRevisionStatus.Published)
                select new DeliveredDayTraining(track.SipatEventId, training == null ? null : (DateTimeOffset?)training.EndsAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<LearningLessonContext?> FindLessonAsync(
        TenantId tenantId, Guid participantId, Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        // assignment, day and lesson in one query: this runs on every save while a video plays
        var company = tenantId.Value;
        return (
                from assignment in Given(company, participantId)
                join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                where assignment.TrackId == trackId &&
                      track.TenantId == company &&
                      lesson.TenantId == company &&
                      lesson.TrackId == trackId &&
                      lesson.Id == lessonId
                // and when its training ends, for the participant's side to leave out one that ended
                select new LearningLessonContext(trackId, lesson.RevisionId, lesson.Id, lesson.ProviderAssetReference, lesson.DurationMilliseconds,
                    lesson.IsBonus, track.OpensOn, db.SipatEvents.Where(training => training.Id == track.SipatEventId)
                        .Select(training => (DateTimeOffset?)training.EndsAt).FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IQueryable<LearningAssignmentEntity> Given(Guid company, Guid participantId) =>
        db.LearningAssignments.AsNoTracking().OfCompany(company)
            .Where(assignment => assignment.ParticipantId == participantId && assignment.RevokedAt == null);

    private async Task<IReadOnlyList<DeliveredDay>> ReadAsync(
        TenantId tenantId, Guid participantId, IQueryable<LearningAssignmentEntity> given, CancellationToken token)
    {
        var trackIds = await given.OrderByDescending(assignment => assignment.AssignedAt)
            .Select(assignment => assignment.TrackId).ToListAsync(token);
        return await reading.ReadAsync(tenantId, trackIds, participantId, token);
    }
}
