namespace SipatOnline.Learning.Application.Quality;

/// <summary>The traffic-light limits live here and nowhere else. The boundary values are "Attention".</summary>
public static class PlaybackQualityThresholds
{
    public static QualityIndicators Evaluate(QualityTotals totals)
    {
        ArgumentNullException.ThrowIfNull(totals);
        var started = totals.Sessions - totals.NeverStarted;
        var playedMilliseconds = totals.WatchedMilliseconds + totals.StallMilliseconds;

        return new QualityIndicators(
            totals.Sessions,
            started,
            Indicator(totals.Sessions > 0 ? totals.NeverStarted * 100d / totals.Sessions : null, NeverStarted),
            Indicator(started > 0 ? totals.StalledSessions * 100d / started : null, StalledSessions),
            Indicator(totals.AverageStartupMilliseconds, Startup),
            Indicator(playedMilliseconds > 0 ? totals.StallMilliseconds * 100d / playedMilliseconds : null, StalledTime));
    }

    public static QualityLevel StalledTime(double percent) => Classify(percent, 1, 3);

    public static QualityLevel StalledSessions(double percent) => Classify(percent, 10, 25);

    public static QualityLevel Startup(double milliseconds) => Classify(milliseconds, 2000, 5000);

    public static QualityLevel NeverStarted(double percent) => Classify(percent, 1, 3);

    private static QualityLevel Classify(double value, double attentionFrom, double poorAfter) =>
        value < attentionFrom ? QualityLevel.Good
        : value <= poorAfter ? QualityLevel.Attention
        : QualityLevel.Poor;

    private static QualityIndicator Indicator(double? value, Func<double, QualityLevel> classify) =>
        value is null ? new QualityIndicator(null, null) : new QualityIndicator(value, classify(value.Value));
}
