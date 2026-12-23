namespace SipatOnline.Learning.Application.PlanSubjects;

/// <param name="Plan">The plan, by its name.</param>
/// <param name="ExcludedCourseIds">The assuntos it cannot use from now on; none leaves everything available.</param>
public sealed record SetPlanSubjectsCommand(string? Plan, IReadOnlyList<Guid>? ExcludedCourseIds);
