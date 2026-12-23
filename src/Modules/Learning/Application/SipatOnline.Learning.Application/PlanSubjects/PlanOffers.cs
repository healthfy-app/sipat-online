using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>The assuntos there are to offer, and the ones each plan leaves out.</summary>
public sealed record PlanOffers(IReadOnlyList<PlanSubject> Subjects, IReadOnlyDictionary<CompanyPlan, IReadOnlySet<Guid>> Excluded);
