using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Infrastructure.Distribution;

namespace SipatOnline.Learning.Infrastructure.Participation;

public sealed class EfLessonProgressStore(PlatformDbContext db) : ILessonProgressStore
{
    public async Task<LearningProgress?> HoldAsync(TenantId tenantId, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        var row = await db.LearningProgress.FromSqlInterpolated($"""
            SELECT * FROM learning."LearningProgress"
            WHERE "TenantId" = {tenantId.Value} AND "ParticipantId" = {participantId} AND "LessonId" = {lessonId} FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ProgressRows.ToDomain(row);
    }

    public Task HoldDayAsync(Guid trackId, CancellationToken cancellationToken) => DayTurn.OfParticipantAsync(db, trackId, cancellationToken);

    public async Task<bool> TryAddAsync(LearningProgress progress, CancellationToken cancellationToken)
    {
        var row = ProgressRows.ToEntity(progress);
        // ON CONFLICT waits for a concurrent insert of the same lesson to finish, then skips. A video that left the day, or
        // a day that left the person, while the page was open has nowhere to go: the page is told that the day changed
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningProgress" ("Id", "TenantId", "ParticipantId", "TrackId", "RevisionId", "LessonId",
                "DurationMilliseconds", "CompletionThresholdPercent", "LastPlaybackPositionMilliseconds", "WatchedRangesJson",
                "FirstStartedAt", "LastAccessedAt", "CompletedAt")
            SELECT {row.Id}, {row.TenantId}, {row.ParticipantId}, {row.TrackId}, {row.RevisionId}, {row.LessonId},
                {row.DurationMilliseconds}, {row.CompletionThresholdPercent}, {row.LastPlaybackPositionMilliseconds},
                {row.WatchedRangesJson}, {row.FirstStartedAt}, {row.LastAccessedAt}, {row.CompletedAt}
            WHERE EXISTS (SELECT 1 FROM learning."LearningLessons" WHERE "Id" = {row.LessonId} AND "RevisionId" = {row.RevisionId})
                AND EXISTS (SELECT 1 FROM learning."LearningAssignments" WHERE "TenantId" = {row.TenantId}
                    AND "ParticipantId" = {row.ParticipantId} AND "TrackId" = {row.TrackId} AND "RevokedAt" IS NULL)
            ON CONFLICT ("TenantId", "ParticipantId", "LessonId") DO NOTHING
            """, cancellationToken);
        return inserted == 1;
    }

    public void Save(LearningProgress progress)
    {
        // the caller holds this row: it is updated by its key, without reading it again. No row updated fails the save
        var row = db.LearningProgress.Local.FirstOrDefault(item => item.Id == progress.Id);
        if (row is null)
        {
            row = new LearningProgressEntity { Id = progress.Id };
            db.LearningProgress.Attach(row);
        }

        ProgressRows.Write(progress, row);
        var entry = db.Entry(row);
        entry.Property(item => item.LastPlaybackPositionMilliseconds).IsModified = true;
        entry.Property(item => item.WatchedRangesJson).IsModified = true;
        entry.Property(item => item.LastAccessedAt).IsModified = true;
        entry.Property(item => item.CompletedAt).IsModified = true;
    }
}
