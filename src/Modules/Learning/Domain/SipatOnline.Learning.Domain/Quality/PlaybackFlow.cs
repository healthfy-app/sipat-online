namespace SipatOnline.Learning.Domain.Quality;

/// <summary>How the video ran: how long it took to start, how much it stopped, how much was watched and what broke it.</summary>
public sealed record PlaybackFlow(
    long? StartupMilliseconds,
    bool NeverStarted,
    int StallCount,
    long StallMilliseconds,
    long WatchedMilliseconds,
    PlaybackErrorKind? ErrorKind)
{
    private const long MaximumStartupMilliseconds = 600_000;
    private const int MaximumStalls = 10_000;
    private const long MaximumMilliseconds = 21_600_000;

    internal bool IsPossible =>
        StartupMilliseconds is null or (>= 0 and <= MaximumStartupMilliseconds)
        && StallCount is >= 0 and <= MaximumStalls
        && StallMilliseconds is >= 0 and <= MaximumMilliseconds
        && WatchedMilliseconds is >= 0 and <= MaximumMilliseconds
        && (ErrorKind is null || Enum.IsDefined(ErrorKind.Value));
}
