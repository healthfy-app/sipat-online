using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.PlanSubjects;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>What each plan leaves out and whose each assunto is; every change goes to the journal.</summary>
internal sealed class FakePlanSubjects(List<string> journal) : IPlanSubjectStore
{
    public Dictionary<CompanyPlan, IReadOnlySet<Guid>> Excluded { get; } = [];

    public Dictionary<Guid, Guid> Owners { get; } = [];

    /// <summary>How many times whose they are was read.</summary>
    public int Reads { get; private set; }

    public Task<IReadOnlySet<Guid>> ExcludedAsync(CompanyPlan plan, CancellationToken cancellationToken) =>
        Task.FromResult(Excluded.GetValueOrDefault(plan) ?? new HashSet<Guid>());

    public Task<IReadOnlyDictionary<Guid, Guid>> OwnersAsync(CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(Owners);
    }

    public Task SetExcludedAsync(CompanyPlan plan, IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken)
    {
        journal.Add("plan:excluded");
        Excluded[plan] = courseIds.ToHashSet();
        return Task.CompletedTask;
    }

    public Task SetOwnerAsync(Guid courseId, Guid? companyId, CancellationToken cancellationToken)
    {
        journal.Add("plan:owner");
        if (companyId is { } owner) Owners[courseId] = owner;
        else Owners.Remove(courseId);
        return Task.CompletedTask;
    }
}
