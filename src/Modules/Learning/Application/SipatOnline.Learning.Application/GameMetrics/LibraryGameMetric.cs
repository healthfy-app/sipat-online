namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How a game of the library goes in every company together.</summary>
public sealed record LibraryGameMetric(Guid Id, int Players, double AverageStars, int Likes, int Dislikes);
