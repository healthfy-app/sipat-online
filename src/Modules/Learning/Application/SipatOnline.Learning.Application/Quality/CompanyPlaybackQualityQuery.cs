namespace SipatOnline.Learning.Application.Quality;

/// <summary>How the videos of a company played: of one of its trainings (the latest, when none is said), on one day or on all.</summary>
public sealed record CompanyPlaybackQualityQuery(Guid CompanyId, Guid? SipatId, int? Day);
