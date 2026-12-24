using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Infrastructure.Participation;

namespace SipatOnline.Learning.Infrastructure.Playback;

public sealed class EfPlaybackGrants(PlatformDbContext db) : IPlaybackGrants
{
    public async Task AddAsync(PlaybackGrant grant, CancellationToken cancellationToken)
    {
        db.PlaybackGrants.Add(new PlaybackGrantEntity
        {
            Id = grant.Id,
            ParticipantId = grant.ParticipantId,
            LessonId = grant.LessonId,
            VideoId = grant.VideoId,
            DurationMilliseconds = grant.DurationMilliseconds,
            StartedAt = grant.StartedAt,
            ExpiresAt = grant.ExpiresAt,
            WatchedRangesJson = ProgressRows.Json(grant.WatchedRanges),
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PlaybackGrant?> HoldAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        // it stays tracked: what the session accepts goes with the progress, in that commit's single batch
        var row = await db.PlaybackGrants
            .FromSqlInterpolated($"""SELECT * FROM learning."PlaybackGrants" WHERE "Id" = {sessionId} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : PlaybackGrant.Reconstitute(
            row.Id, new GrantedVideo(row.ParticipantId, row.LessonId, row.VideoId, row.DurationMilliseconds),
            row.StartedAt, row.ExpiresAt, ProgressRows.Ranges(row.WatchedRangesJson));
    }

    public void Save(PlaybackGrant grant) =>
        db.PlaybackGrants.Local.Single(row => row.Id == grant.Id).WatchedRangesJson = ProgressRows.Json(grant.WatchedRanges);
}
