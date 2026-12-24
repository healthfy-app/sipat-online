using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Infrastructure.Participation;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Lessons;

public sealed class EfLessonMediaStore(PlatformDbContext db, TimeProvider clock) : ILessonMediaStore
{
    public async Task<LessonMedia?> FindAssignedCatalogMediaAsync(
        Guid tenantId, Guid participantId, Guid lessonId, TrainingFreeze freeze, CancellationToken cancellationToken)
    {
        var lesson = await AssignedAsync(tenantId, participantId, lessonId, freeze, cancellationToken);
        if (lesson is null || LessonReference.LibraryVideo(lesson.ProviderAssetReference) is not { } videoId) return null;

        var video = await db.PlatformCourseVideos.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == videoId, cancellationToken);
        return video is null || video.Status != nameof(PlatformVideoStatus.Ready)
            ? null
            : new LessonMedia(videoId, video.ContentType, video.HasSd480, video.HasFhd1080);
    }

    /// <summary>The lesson, when it counts, is of the current version of a day already open and that day was given to the person.</summary>
    private Task<LearningLessonEntity?> AssignedAsync(
        Guid tenantId, Guid participantId, Guid lessonId, TrainingFreeze freeze, CancellationToken cancellationToken)
    {
        var today = DayOpening.Today(clock);
        return db.LearningLessons.AsNoTracking().StillRunning(db, freeze).SingleOrDefaultAsync(item =>
            item.Id == lessonId && item.TenantId == tenantId && !item.IsBonus &&
            db.LearningTracks.Any(track => track.Id == item.TrackId && track.TenantId == tenantId &&
                track.CurrentRevisionId == item.RevisionId && (track.OpensOn == null || track.OpensOn <= today)) &&
            db.LearningAssignments.Any(assignment => assignment.TrackId == item.TrackId &&
                assignment.TenantId == tenantId && assignment.ParticipantId == participantId &&
                assignment.RevokedAt == null), cancellationToken);
    }
}
