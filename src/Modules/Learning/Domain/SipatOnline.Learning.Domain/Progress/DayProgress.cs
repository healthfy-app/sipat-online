namespace SipatOnline.Learning.Domain.Progress;

/// <summary>How far someone is in a day. The extras (YouTube and Vimeo videos that are only listed) are in none of these numbers.</summary>
public static class DayProgress
{
    private const int Finished = 100;
    private const int AlmostFinished = 99;

    /// <summary>Whether every video that counts was finished; a day with none is never finished.</summary>
    public static bool IsDone(int lessons, int completed) => lessons > 0 && completed == lessons;

    /// <summary>
    /// The time watched over the length of the day. A hundred is only for who finished every video: while one is missing it
    /// stops at 99, so no screen says the day is over before it is.
    /// </summary>
    public static int Percentage(int lessons, int completed, long totalMilliseconds, long watchedMilliseconds) =>
        IsDone(lessons, completed) ? Finished
        : totalMilliseconds == 0 ? 0
        : Math.Min(AlmostFinished, (int)(watchedMilliseconds * 100m / totalMilliseconds));
}
