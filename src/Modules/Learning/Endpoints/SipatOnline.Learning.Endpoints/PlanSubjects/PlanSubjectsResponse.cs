using SipatOnline.Learning.Application.PlanSubjects;

namespace SipatOnline.Learning.Endpoints.PlanSubjects;

/// <param name="Excluded">The assuntos each plan cannot use, by the name of the plan.</param>
public sealed record PlanSubjectsResponse(IReadOnlyList<PlanSubjectCourse> Courses, IReadOnlyDictionary<string, IReadOnlyList<Guid>> Excluded)
{
    public static PlanSubjectsResponse From(PlanOffers offers) => new(
        offers.Subjects.Select(PlanSubjectCourse.From).ToArray(),
        offers.Excluded.ToDictionary(plan => plan.Key.ToString(), plan => (IReadOnlyList<Guid>)plan.Value.ToArray()));
}
