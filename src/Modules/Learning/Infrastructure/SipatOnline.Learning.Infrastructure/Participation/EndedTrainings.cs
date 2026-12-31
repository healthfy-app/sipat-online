using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>
/// The participants' side without the days of a training that ended, when the freeze applies. It only filters: who is
/// frozen, and from when, is decided by <see cref="ITrainingWindow"/>. Without the freeze the query is left as it is.
/// </summary>
internal static class EndedTrainings
{
    public static IQueryable<LearningAssignmentEntity> StillRunning(
        this IQueryable<LearningAssignmentEntity> assignments, PlatformDbContext db, TrainingFreeze freeze)
    {
        if (!freeze.Applies) return assignments;
        var ended = Ended(db, freeze.EndedBy);
        return assignments.Where(assignment => !ended.Contains(assignment.TrackId));
    }

    public static IQueryable<LearningLessonEntity> StillRunning(
        this IQueryable<LearningLessonEntity> lessons, PlatformDbContext db, TrainingFreeze freeze)
    {
        if (!freeze.Applies) return lessons;
        var ended = Ended(db, freeze.EndedBy);
        return lessons.Where(lesson => !ended.Contains(lesson.TrackId));
    }

    public static IQueryable<LearningTrackEntity> StillRunning(
        this IQueryable<LearningTrackEntity> days, PlatformDbContext db, TrainingFreeze freeze)
    {
        if (!freeze.Applies) return days;
        var ended = Ended(db, freeze.EndedBy);
        return days.Where(track => !ended.Contains(track.Id));
    }

    /// <summary>
    /// The days whose training ends at or before <paramref name="endedBy"/>, the Brasília midnight that began today: their
    /// last day is over. The instant comes ready, so the comparison stays one the database runs.
    /// </summary>
    private static IQueryable<Guid> Ended(PlatformDbContext db, DateTimeOffset endedBy) =>
        db.LearningTracks
            .Where(track => db.SipatEvents.Any(training => training.Id == track.SipatEventId && training.EndsAt <= endedBy))
            .Select(track => track.Id);
}
