namespace SipatOnline.Learning.Application.Participation;

/// <summary>The participant's home in one answer: the days of every training, and each day with its videos.</summary>
public sealed record LearningHome(IReadOnlyList<LearningTrackCard> Tracks, IReadOnlyList<LearningExperience> Experiences)
{
    private const int DaysWithVideos = 100;

    /// <summary>Every day in the list, and the first hundred of them whole, each as it is told today (<see cref="DayTelling"/>).</summary>
    public static LearningHome Of(IReadOnlyList<LearningExperience> days, TimeProvider clock) => new(
        days.Select(day => DayTelling.Told(day.Track, clock)).ToArray(),
        days.Take(DaysWithVideos).Select(day => DayTelling.Told(day, clock)).ToArray());
}
