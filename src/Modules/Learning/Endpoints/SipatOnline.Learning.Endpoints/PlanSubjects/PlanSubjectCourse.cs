using SipatOnline.Learning.Application.PlanSubjects;

namespace SipatOnline.Learning.Endpoints.PlanSubjects;

/// <summary>An assunto of the catalog; CompanyId is set when it belongs to one company (its internal videos).</summary>
public sealed record PlanSubjectCourse(Guid Id, string Title, string? Description, int VideoCount, Guid? CategoryId = null, Guid? CompanyId = null)
{
    public static PlanSubjectCourse From(PlanSubject subject) => new(
        subject.Course.Id, subject.Course.Title, subject.Course.Description, subject.Course.Videos.Count, subject.Course.CategoryId, subject.CompanyId);
}
