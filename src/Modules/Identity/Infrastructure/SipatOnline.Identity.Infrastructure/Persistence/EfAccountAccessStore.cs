using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The access of the people of a company, read and written. What changes is saved with the transaction.</summary>
public sealed class EfAccountAccessStore(PlatformDbContext db, UnitCoordination coordination, ICompanySeats seats) : IAccountAccessStore
{
    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        CompanyLevels.LockCompanyAsync(db, tenantId.Value, cancellationToken);

    public async Task<IReadOnlyList<AccessHolder>> ChangingAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var changing = db.People(tenantId.Value).Where(user => userIds.Contains(user.Id) && user.IsActive != isActive);
        var ids = await changing.Select(user => user.Id).ToListAsync(cancellationToken);
        var administrators = (await changing.OnlyAdministrators(db).Select(user => user.Id).ToListAsync(cancellationToken)).ToHashSet();
        return ids.Select(id => new AccessHolder(id, administrators.Contains(id))).ToArray();
    }

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        CompanyLevels.OthersAdministerAsync(db, tenantId.Value, leaving, cancellationToken);

    public Task<DomainError?> NoRoomAsync(TenantId tenantId, int adding, bool told, CancellationToken cancellationToken) =>
        seats.RefusalAsync(tenantId.Value, adding, told, cancellationToken);

    public async Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken)
    {
        foreach (var account in await db.People(tenantId.Value).Where(user => userIds.Contains(user.Id)).ToListAsync(cancellationToken))
        {
            account.IsActive = isActive;
            // whoever read the account before (a sheet being imported) sees it changed, as UserManager would make it
            account.ConcurrencyStamp = Guid.NewGuid().ToString();
            // a deactivated account's open sessions end with it: the new stamp makes their cookies stop being accepted
            if (!isActive) account.SecurityStamp = CompanyLevels.NewStamp();
        }
    }

    public Task RevokeCoordinationAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        coordination.RevokeAsync(tenantId.Value, userIds, cancellationToken);
}
