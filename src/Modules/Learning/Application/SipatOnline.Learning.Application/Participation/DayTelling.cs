using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day as its participant is told of it: one that has not opened yet says so, and goes without its videos.</summary>
public static class DayTelling
{
    public static LearningTrackCard Told(LearningTrackCard track, TimeProvider clock) =>
        DayOpening.IsClosed(track.OpensOn, clock) ? track with { IsLocked = true } : track;

    public static LearningExperience Told(LearningExperience experience, TimeProvider clock) =>
        Told(experience.Track, clock) is { IsLocked: true } closed ? new LearningExperience(closed, []) : experience;
}
