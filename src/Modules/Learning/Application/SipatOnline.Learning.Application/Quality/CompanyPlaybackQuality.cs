using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

public sealed record CompanyPlaybackQuality(
    Guid CompanyId,
    string CompanyName,
    string CompanyKey,
    IReadOnlyList<SipatOption> Sipats,
    Guid? SipatId,
    int? Day,
    IReadOnlyList<int> Days,
    QualityIndicators Indicators,
    IReadOnlyList<HourBucket> ByHour,
    IReadOnlyList<QualityBreakdownItem> ByConnection,
    IReadOnlyList<QualityBreakdownItem> ByDevice,
    IReadOnlyList<QualityBreakdownItem> ByQuality,
    IReadOnlyList<QualityBreakdownItem> ByDay,
    IReadOnlyList<VideoQualityItem> Videos,
    IReadOnlyList<ProblemParticipant> People,
    IReadOnlyList<QualityBreakdownItem> ByDelivery);
