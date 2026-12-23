using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>Which assuntos of the catalog each plan leaves out, and which belong to one company (its internal videos).</summary>
public interface IPlanSubjectStore
{
    /// <summary>The assuntos a plan cannot use. Everything else in the catalog is available to it.</summary>
    Task<IReadOnlySet<Guid>> ExcludedAsync(CompanyPlan plan, CancellationToken cancellationToken);

    /// <summary>The company of each assunto that belongs to one, every company's.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> OwnersAsync(CancellationToken cancellationToken);

    /// <summary>The plan leaves out these, and no other.</summary>
    Task SetExcludedAsync(CompanyPlan plan, IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken);

    /// <summary>The assunto belongs to this company from now on; with none, to everyone.</summary>
    Task SetOwnerAsync(Guid courseId, Guid? companyId, CancellationToken cancellationToken);
}
