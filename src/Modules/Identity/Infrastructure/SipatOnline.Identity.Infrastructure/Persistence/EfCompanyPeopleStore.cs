using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The people of a company: everyone with the participant's profile, whoever administers it too.</summary>
public sealed class EfCompanyPeopleStore(PlatformDbContext db) : ICompanyPeopleStore
{
    public async Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        (await FindManyAsync(tenantId, [userId], cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<PersonStanding>> FindManyAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var people = await db.People(tenantId.Value).AsNoTracking().Where(user => userIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.UnitId,
                user.IsActive,
                user.EmployeeIdentifier,
                user.NormalizedEmployeeIdentifier
            })
            .ToListAsync(cancellationToken);
        var levels = await CompanyLevels.OfAsync(db, tenantId.Value, userIds, cancellationToken);
        return people.Select(person => new PersonStanding(
            tenantId,
            person.Id,
            person.DisplayName,
            person.UnitId,
            levels.GetValueOrDefault(person.Id),
            person.IsActive,
            person.EmployeeIdentifier,
            person.NormalizedEmployeeIdentifier)).ToArray();
    }

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        CompanyLevels.LockCompanyAsync(db, tenantId.Value, cancellationToken);

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        CompanyLevels.OthersAdministerAsync(db, tenantId.Value, leaving, cancellationToken);
}
