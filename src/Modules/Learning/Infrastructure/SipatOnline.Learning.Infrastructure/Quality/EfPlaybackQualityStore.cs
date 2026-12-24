using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Infrastructure.Quality;

public sealed class EfPlaybackQualityStore(PlatformDbContext dbContext, TimeProvider clock) : IPlaybackQualityStore
{
    public async Task<bool> UpsertAsync(
        Guid tenantId,
        Guid participantId,
        PlaybackQualityReport report,
        CancellationToken cancellationToken)
    {
        if (await PlaceAsync(tenantId, report.Session.LessonId, cancellationToken) is not { } place) return false;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var existing = await dbContext.PlaybackQualitySessions.AcrossCompanies()
                .SingleOrDefaultAsync(item => item.Id == report.Id, cancellationToken);
            if (existing is not null && (existing.TenantId != tenantId || existing.ParticipantId != participantId))
            {
                return false;
            }

            var entity = existing ?? new PlaybackQualitySessionEntity
            {
                Id = report.Id,
                TenantId = tenantId,
                ParticipantId = participantId
            };
            Fill(entity, report, place);
            if (existing is null)
            {
                dbContext.PlaybackQualitySessions.Add(entity);
            }

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException exception) when (existing is null && attempt == 0 && exception.IsUniqueViolation())
            {
                // Two requests inserted the same Id at once: look again and decide who owns it.
                dbContext.Entry(entity).State = EntityState.Detached;
            }
        }

        return false;
    }

    /// <summary>Where the video is in the company's trainings; none when it is not in any of them, or is an extra.</summary>
    private async Task<Place?> PlaceAsync(Guid tenantId, Guid lessonId, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.LearningLessons.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.Id == lessonId && !item.IsBonus)
            .Select(item => new { item.TrackId, item.ProviderAssetReference })
            .FirstOrDefaultAsync(cancellationToken);
        if (lesson is null) return null;

        var track = await dbContext.LearningTracks.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.Id == lesson.TrackId)
            .Select(item => new { item.SipatEventId, item.DayPosition })
            .FirstOrDefaultAsync(cancellationToken);
        return track is null
            ? null
            : new Place(lesson.TrackId, track.SipatEventId, track.DayPosition, LessonReference.LibraryVideo(lesson.ProviderAssetReference));
    }

    private void Fill(PlaybackQualitySessionEntity entity, PlaybackQualityReport report, Place place)
    {
        var (session, flow, picture, viewer, delivery) = (report.Session, report.Flow, report.Picture, report.Viewer, report.Delivery);
        entity.TrackId = place.TrackId;
        entity.SipatEventId = place.SipatEventId;
        entity.DayPosition = place.DayPosition;
        entity.LessonId = session.LessonId;
        entity.VideoId = place.VideoId;
        entity.PlaybackSessionId = session.PlaybackSessionId;
        entity.StartedAt = session.StartedAt;
        entity.TimezoneOffsetMinutes = session.TimezoneOffsetMinutes;
        entity.StartupMilliseconds = flow.StartupMilliseconds;
        entity.NeverStarted = flow.NeverStarted;
        entity.StallCount = flow.StallCount;
        entity.StallMilliseconds = flow.StallMilliseconds;
        entity.WatchedMilliseconds = flow.WatchedMilliseconds;
        entity.ErrorKind = flow.ErrorKind?.ToString();
        entity.Quality = picture.Quality;
        entity.QualitySwitches = picture.QualitySwitches;
        entity.ConnectionType = viewer.ConnectionType;
        entity.DownlinkMbps = viewer.DownlinkMbps;
        entity.Device = viewer.Device.ToString();
        entity.Delivery = delivery.Way;
        entity.FallbackReason = delivery.FallbackReason;
        entity.ReceivedAt = clock.GetUtcNow();
    }

    /// <summary>The training, the day and the video of the library a report is of.</summary>
    private sealed record Place(Guid TrackId, Guid SipatEventId, int? DayPosition, Guid? VideoId);
}
