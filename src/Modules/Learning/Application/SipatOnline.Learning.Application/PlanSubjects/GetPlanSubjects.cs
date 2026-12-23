using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>Which assuntos each plan can use: everything published is available unless taken out.</summary>
public sealed class GetPlanSubjects(CatalogAccess access, ICourseReads courses, IPlanSubjectStore subjects) : IUseCase<GetPlanSubjectsQuery, PlanOffers>
{
    public async Task<Result<PlanOffers>> HandleAsync(GetPlanSubjectsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var owners = await subjects.OwnersAsync(cancellationToken);
        var offered = (await courses.ListAsync(cancellationToken))
            .Where(course => course.Status == PlatformCourseStatus.Published && course.Videos.Count > 0)
            .Select(course => new PlanSubject(course, owners.TryGetValue(course.Id, out var owner) ? owner : null))
            .ToArray();
        var excluded = new Dictionary<CompanyPlan, IReadOnlySet<Guid>>();
        foreach (var plan in Enum.GetValues<CompanyPlan>()) excluded[plan] = await subjects.ExcludedAsync(plan, cancellationToken);
        return Result<PlanOffers>.Success(new PlanOffers(offered, excluded));
    }
}
