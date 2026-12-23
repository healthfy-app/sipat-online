namespace SipatOnline.Learning.Application.PlanSubjects;

/// <param name="CompanyId">None gives it back to everyone.</param>
public sealed record SetSubjectCompanyCommand(Guid CourseId, Guid? CompanyId);
