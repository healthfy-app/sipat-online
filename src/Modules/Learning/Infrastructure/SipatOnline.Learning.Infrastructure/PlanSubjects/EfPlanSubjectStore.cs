using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Application.PlanSubjects;

namespace SipatOnline.Learning.Infrastructure.PlanSubjects;

/// <summary>A row for each assunto a plan leaves out, and one for each assunto of a company: no row is the usual, open to every plan and company.</summary>
public sealed class EfPlanSubjectStore(PlatformDbContext db) : IPlanSubjectStore
{
    public async Task<IReadOnlySet<Guid>> ExcludedAsync(CompanyPlan plan, CancellationToken cancellationToken) =>
        (await db.PlanSubjectExclusions.AsNoTracking().Where(item => item.Plan == (int)plan)
            .Select(item => item.CourseId).ToListAsync(cancellationToken)).ToHashSet();

    // what belongs to the other companies is asked on purpose: it is what stays hidden from this one
    public async Task<IReadOnlyDictionary<Guid, Guid>> OwnersAsync(CancellationToken cancellationToken) =>
        await db.CompanySubjects.AsNoTracking().AcrossCompanies()
            .ToDictionaryAsync(item => item.CourseId, item => item.TenantId, cancellationToken);

    public async Task SetExcludedAsync(CompanyPlan plan, IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken)
    {
        var current = await db.PlanSubjectExclusions.Where(item => item.Plan == (int)plan).ToListAsync(cancellationToken);
        db.PlanSubjectExclusions.RemoveRange(current.Where(item => !courseIds.Contains(item.CourseId)));
        db.PlanSubjectExclusions.AddRange(courseIds.Except(current.Select(item => item.CourseId))
            .Select(courseId => new PlanSubjectExclusionEntity { Plan = (int)plan, CourseId = courseId }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetOwnerAsync(Guid courseId, Guid? companyId, CancellationToken cancellationToken)
    {
        var current = await db.CompanySubjects.SingleOrDefaultAsync(item => item.CourseId == courseId, cancellationToken);
        if (current is not null && companyId is { } other) current.TenantId = other;
        else if (current is not null) db.CompanySubjects.Remove(current);
        else if (companyId is { } owner) db.CompanySubjects.Add(new CompanySubjectEntity { CourseId = courseId, TenantId = owner });
        await db.SaveChangesAsync(cancellationToken);
    }
}
