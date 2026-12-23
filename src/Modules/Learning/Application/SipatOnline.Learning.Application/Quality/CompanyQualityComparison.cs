namespace SipatOnline.Learning.Application.Quality;

public sealed record CompanyQualityComparison(DateOnly From, DateOnly To, IReadOnlyList<CompanyQualityItem> Companies);
