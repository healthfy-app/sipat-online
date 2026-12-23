using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Sipats;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Programs;

public sealed class EfProgramTrainings(PlatformDbContext db, TrainingReach reach) : IProgramTrainings
{
    public async Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken)
    {
        var found = await reach.FindAsync(tenantId, sipatId, changes, cancellationToken);
        return found.IsSuccess ? Result<ProgramTraining>.Success(Of(found.Value)) : Result<ProgramTraining>.Failure(found.Error);
    }

    public async Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) =>
        (await db.SipatEvents.AsNoTracking().SingleAsync(item => item.Id == sipatId, cancellationToken)).CourseId;

    public void Publish(Guid sipatId) => Tracked(sipatId).Status = SipatEventStatus.Published;

    public void SetPeriod(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var sipat = Tracked(sipatId);
        sipat.StartsAt = startsAt;
        sipat.EndsAt = endsAt;
    }

    public async Task<ProgramUse> UseAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var trackIds = await TrackIdsAsync(sipatId, cancellationToken);
        var revisionIds = await RevisionIdsAsync(trackIds, cancellationToken);
        var started = await db.LearningProgress.AnyAsync(progress => trackIds.Contains(progress.TrackId), cancellationToken)
            || await db.LearningActivityOutcomes.AnyAsync(outcome => revisionIds.Contains(outcome.RevisionId), cancellationToken)
            || await db.ParticipationCertificates.AnyAsync(certificate => certificate.SipatEventId == sipatId, cancellationToken);
        return new ProgramUse(trackIds.Count > 0, started);
    }

    public async Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        var trackIds = await TrackIdsAsync(training.Id, cancellationToken);
        if (trackIds.Count > 0)
        {
            var revisionIds = await RevisionIdsAsync(trackIds, cancellationToken);
            // an ended training takes what its participants did with it (the certificates stay: they carry their own copy)
            await db.LearningProgress.Where(item => trackIds.Contains(item.TrackId)).ExecuteDeleteAsync(cancellationToken);
            await db.LearningActivityOutcomes.Where(item => revisionIds.Contains(item.RevisionId)).ExecuteDeleteAsync(cancellationToken);
            // the days it delivered, which nobody opened, leave with it
            await db.LearningAssignments.Where(item => trackIds.Contains(item.TrackId)).ExecuteDeleteAsync(cancellationToken);
            await db.LearningContentSnapshots.Where(item => revisionIds.Contains(item.RevisionId)).ExecuteDeleteAsync(cancellationToken);
            await db.LearningLessons.Where(item => trackIds.Contains(item.TrackId)).ExecuteDeleteAsync(cancellationToken);
            await db.LearningTrackRevisions.Where(item => trackIds.Contains(item.TrackId)).ExecuteDeleteAsync(cancellationToken);
            await db.LearningTracks.Where(item => trackIds.Contains(item.Id)).ExecuteDeleteAsync(cancellationToken);
        }

        await CommentRetention.OfTrainingAsync(db, training.TenantId, training.Id, cancellationToken);
        // the draws of its end go with it, their urns and picks too
        var draws = db.PrizeDraws.OfCompany(training.TenantId).Where(item => item.SipatEventId == training.Id).Select(item => item.Id);
        await db.PrizeDrawPicks.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDrawPhotos.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDrawEntries.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDraws.OfCompany(training.TenantId).Where(item => item.SipatEventId == training.Id).ExecuteDeleteAsync(cancellationToken);
        var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == training.CourseId, cancellationToken);
        db.SipatEvents.Remove(Tracked(training.Id));
        await db.SaveChangesAsync(cancellationToken);
        if (course is not null)
        {
            db.PlatformCourses.Remove(course);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken) =>
        db.GameModules.AcrossCompanies()
            .AnyAsync(module => gameIds.Contains(module.Id) && module.TenantId != null && module.TenantId != tenantId, cancellationToken);

    private Task<List<Guid>> TrackIdsAsync(Guid sipatId, CancellationToken cancellationToken) =>
        db.LearningTracks.Where(track => track.SipatEventId == sipatId).Select(track => track.Id).ToListAsync(cancellationToken);

    private Task<List<Guid>> RevisionIdsAsync(List<Guid> trackIds, CancellationToken cancellationToken) =>
        db.LearningTrackRevisions.Where(revision => trackIds.Contains(revision.TrackId)).Select(revision => revision.Id).ToListAsync(cancellationToken);

    /// <summary>The training found to change, still tracked.</summary>
    private SipatEventEntity Tracked(Guid sipatId) =>
        db.SipatEvents.Local.FirstOrDefault(item => item.Id == sipatId)
            ?? throw new InvalidOperationException("The training is changed only after it is found to change.");

    private static ProgramTraining Of(SipatEventEntity sipat) =>
        new(sipat.Id, sipat.TenantId, sipat.CourseId, sipat.Status == SipatEventStatus.Cancelled, sipat.Status == SipatEventStatus.Published, sipat.EndsAt);
}
