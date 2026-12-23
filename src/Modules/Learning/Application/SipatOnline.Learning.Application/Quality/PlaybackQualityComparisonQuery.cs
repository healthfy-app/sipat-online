namespace SipatOnline.Learning.Application.Quality;

/// <summary>Every company side by side, between two dates; not said, the last 90 days.</summary>
public sealed record PlaybackQualityComparisonQuery(DateOnly? From, DateOnly? To);
