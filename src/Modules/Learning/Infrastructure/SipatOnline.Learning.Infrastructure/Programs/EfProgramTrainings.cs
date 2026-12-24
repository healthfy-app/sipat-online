using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Infrastructure.Distribution;
using SipatOnline.Learning.Infrastructure.Draws;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>The company's trainings and what the days left under them. The record itself is the Sipats module's (<see cref="ITrainingRecords"/>).</summary>
public sealed class EfProgramTrainings(PlatformDbContext db, TrainingReach reach, ITrainingRecords records) : IProgramTrainings
{
    public async Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken)
    {
        var found = await reach.FindAsync(tenantId, sipatId, changes, cancellationToken);
        return found.IsSuccess ? Result<ProgramTraining>.Success(Of(found.Value)) : Result<ProgramTraining>.Failure(found.Error);
    }

    public Task<Guid?> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) =>
        db.SipatEvents.Where(item => item.Id == sipatId).Select(item => (Guid?)item.CourseId).SingleOrDefaultAsync(cancellationToken);

    public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken) => records.HoldAsync(sipatId, cancellationToken);

    public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken) => records.PublishAsync(sipatId, cancellationToken);

    public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) =>
        records.SetPeriodAsync(sipatId, startsAt, endsAt, cancellationToken);

    public async Task<ProgramUse> HoldUseAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var trackIds = await TrackIdsAsync(sipatId, cancellationToken);
        await DayTurn.OfChangeAsync(db, trackIds, cancellationToken);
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

        // the draws of its end go with it, their urns and picks too. Whoever is making one finishes first, and whoever comes
        // to make one finds no training. The draws before what is theirs: one being drawn at this moment is waited for, and
        // what it leaves goes as well
        await DrawTurn.OfTrainingAsync(db, training.Id, cancellationToken);
        var draws = await db.PrizeDraws.OfCompany(training.TenantId).Where(item => item.SipatEventId == training.Id)
            .Select(item => item.Id).ToListAsync(cancellationToken);
        await db.PrizeDraws.OfCompany(training.TenantId).Where(item => draws.Contains(item.Id)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDrawPicks.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDrawPhotos.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        await db.PrizeDrawEntries.Where(item => draws.Contains(item.DrawId)).ExecuteDeleteAsync(cancellationToken);
        var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == training.CourseId, cancellationToken);
        await records.DeleteAsync(training.Id, cancellationToken);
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

    private static ProgramTraining Of(SipatEventEntity sipat) =>
        new(sipat.Id, sipat.TenantId, sipat.CourseId, sipat.Status == SipatEventStatus.Cancelled, sipat.Status == SipatEventStatus.Published,
            sipat.StartsAt, sipat.EndsAt);
}
