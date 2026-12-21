namespace SipatOnline.Learning.Application.Distribution;

public sealed record CompanyLearningCatalog(IReadOnlyList<DistributionEvent> Events, IReadOnlyList<DistributionCourse> Courses);
