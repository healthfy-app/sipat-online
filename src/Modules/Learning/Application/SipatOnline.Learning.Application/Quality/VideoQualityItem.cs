using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

public sealed record VideoQualityItem(Guid? VideoId, string Title, QualityIndicators Indicators);
