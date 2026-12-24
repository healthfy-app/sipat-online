namespace SipatOnline.Learning.Domain.Quality;

public sealed record QualityIndicators(
    int Sessions,
    int StartedSessions,
    QualityIndicator NeverStartedPercent,
    QualityIndicator StalledSessionsPercent,
    QualityIndicator AverageStartupMilliseconds,
    QualityIndicator StalledTimePercent);
