using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

public sealed record CompanyQualityItem(Guid CompanyId, string Name, QualityIndicators Indicators);
