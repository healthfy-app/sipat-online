namespace SipatOnline.Learning.Endpoints.PlanSubjects;

public sealed record SetPlanSubjectsRequest(IReadOnlyList<Guid>? ExcludedCourseIds);
