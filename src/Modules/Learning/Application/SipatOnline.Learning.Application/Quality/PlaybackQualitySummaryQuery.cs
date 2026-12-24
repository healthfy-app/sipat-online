namespace SipatOnline.Learning.Application.Quality;

/// <summary>The same as <see cref="CompanyPlaybackQualityQuery"/>, as the page the operator takes to the client.</summary>
public sealed record PlaybackQualitySummaryQuery(Guid CompanyId, Guid? SipatId, int? Day);
