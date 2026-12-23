using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Tracks;

public sealed class EfTrackStore(PlatformDbContext db) : ITrackStore
{
    public Task<bool> TrainingExistsAsync(TenantId tenantId, Guid sipatEventId, CancellationToken cancellationToken) =>
        db.SipatEvents.AsNoTracking().OfCompany(tenantId.Value)
            .AnyAsync(training => training.Id == sipatEventId && training.Status != SipatEventStatus.Cancelled, cancellationToken);

    public void Add(LearningTrack track, LearningTrackRevision initialRevision)
    {
        db.LearningTracks.Add(TrackRows.ToEntity(track));
        AddRevision(initialRevision);
    }

    public async Task<LearningTrack?> FindAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken)
    {
        var row = await db.LearningTracks.AsNoTracking().OfCompany(tenantId.Value)
            .SingleOrDefaultAsync(track => track.Id == trackId, cancellationToken);
        return row is null ? null : TrackRows.ToDomain(row);
    }

    public async Task<LearningTrackRevision?> FindDraftAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken)
    {
        var row = await db.LearningTrackRevisions.AsNoTracking().OfCompany(tenantId.Value)
            .Where(revision => revision.TrackId == trackId && revision.Status == nameof(LearningTrackRevisionStatus.Draft))
            .OrderByDescending(revision => revision.RevisionNumber)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : await WithLessonsAsync(row, cancellationToken);
    }

    public async Task<LearningTrackRevision?> FindCurrentAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken)
    {
        var row = await db.LearningTrackRevisions.AsNoTracking().OfCompany(tenantId.Value)
            .Where(revision => revision.TrackId == trackId && revision.Status == nameof(LearningTrackRevisionStatus.Published) &&
                db.LearningTracks.Any(track => track.Id == trackId && track.CurrentRevisionId == revision.Id))
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : await WithLessonsAsync(row, cancellationToken);
    }

    public void AddRevision(LearningTrackRevision revision)
    {
        db.LearningTrackRevisions.Add(TrackRows.ToEntity(revision));
        db.LearningLessons.AddRange(revision.Lessons.Select(lesson => TrackRows.ToEntity(lesson, revision)));
    }

    public async Task SaveRevisionAsync(LearningTrack track, LearningTrackRevision revision, CancellationToken cancellationToken)
    {
        var company = track.TenantId.Value;
        var row = await db.LearningTrackRevisions.OfCompany(company)
            .SingleAsync(item => item.TrackId == track.Id && item.Id == revision.Id, cancellationToken);
        row.Status = revision.Status.ToString();
        row.PublishedAt = revision.PublishedAt;

        var kept = await db.LearningLessons.OfCompany(company).Where(lesson => lesson.RevisionId == revision.Id)
            .Select(lesson => lesson.Id).ToListAsync(cancellationToken);
        db.LearningLessons.AddRange(revision.Lessons.Where(lesson => !kept.Contains(lesson.Id)).Select(lesson => TrackRows.ToEntity(lesson, revision)));

        if (revision.Status != LearningTrackRevisionStatus.Published) return;
        var day = await db.LearningTracks.OfCompany(company).SingleAsync(item => item.Id == track.Id, cancellationToken);
        day.CurrentRevisionId = track.CurrentRevisionId;
    }

    private async Task<LearningTrackRevision> WithLessonsAsync(LearningTrackRevisionEntity row, CancellationToken cancellationToken)
    {
        var lessons = await db.LearningLessons.AsNoTracking().OfCompany(row.TenantId).Where(lesson => lesson.RevisionId == row.Id)
            .OrderBy(lesson => lesson.Position).ToListAsync(cancellationToken);
        return TrackRows.ToDomain(row, lessons.Select(TrackRows.ToDomain).ToArray());
    }
}
