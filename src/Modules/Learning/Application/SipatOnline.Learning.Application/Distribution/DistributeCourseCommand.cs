namespace SipatOnline.Learning.Application.Distribution;

public sealed record DistributeCourseCommand(Guid CompanyId, Guid SipatId, Guid CourseId);
