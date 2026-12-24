using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>A group of sessions. The key is lower case; null means the browser gave no value.</summary>
public sealed record QualityBucket(string? Key, QualityTotals Totals);
