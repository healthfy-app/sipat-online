namespace SipatOnline.Learning.Application.Quality;

public sealed record QualityAggregate(
    QualityTotals Totals,
    IReadOnlyList<HourBucket> ByHour,
    IReadOnlyList<QualityBucket> ByConnection,
    IReadOnlyList<QualityBucket> ByDevice,
    IReadOnlyList<QualityBucket> ByQuality,
    IReadOnlyList<QualityBucket> ByDay,
    IReadOnlyList<VideoQualityRow> Videos,
    IReadOnlyList<ProblemParticipant> People,
    IReadOnlyList<int> Days,
    // "storage" (straight from it), "server" (through the API) or null (an app from before this was measured)
    IReadOnlyList<QualityBucket>? ByDelivery = null);
