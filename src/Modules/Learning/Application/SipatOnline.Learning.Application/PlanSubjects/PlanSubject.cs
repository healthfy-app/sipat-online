using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>An assunto the plans can offer.</summary>
/// <param name="CompanyId">The company it belongs to, when it is one's internal videos.</param>
public sealed record PlanSubject(PlatformCourse Course, Guid? CompanyId);
