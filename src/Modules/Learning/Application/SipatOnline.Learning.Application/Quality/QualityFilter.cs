namespace SipatOnline.Learning.Application.Quality;

/// <summary>The sessions a question is about: the ones of one training of a company, on one day of it or on all.</summary>
public sealed record QualityFilter(Guid CompanyId, Guid TrainingId, int? Day);
