using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

public sealed record CompanyQualityTotals(Guid CompanyId, string Name, QualityTotals Totals);
