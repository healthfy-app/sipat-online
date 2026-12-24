using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The sessions of one video (or of one person), added up.</summary>
public sealed record QualityGroup(Guid Key, QualityTotals Totals);
