using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Platform;

/// <summary>Whoever administers is one of them too: the company is held while it is seen that somebody stays.</summary>
public sealed class EfPlatformEmployeeStatusStore(PlatformDbContext dbContext, UnitCoordination coordination) : IPlatformEmployeeStatusStore
{
    public async Task<Result<IReadOnlyList<Guid>>?> SetActiveAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken)
    {
        if (!await dbContext.Tenants.Companies().AnyAsync(tenant => tenant.Id == tenantId, cancellationToken))
        {
            return null;
        }

        // whoever administers is one of them too: the company is held while it is seen that somebody stays
        await CompanyLevels.LockCompanyAsync(dbContext, tenantId, cancellationToken);
        var users = await dbContext.People(tenantId)
            .Where(user => userIds.Contains(user.Id) && user.IsActive != isActive)
            .ToListAsync(cancellationToken);
        var ids = users.Select(user => user.Id).ToArray();
        if (!isActive && await dbContext.Users.Where(user => ids.Contains(user.Id)).OnlyAdministrators(dbContext).AnyAsync(cancellationToken) &&
            !await CompanyLevels.OthersAdministerAsync(dbContext, tenantId, ids, cancellationToken))
        {
            return Result<IReadOnlyList<Guid>>.Failure(IdentityErrors.LastAdministrator);
        }

        if (isActive && await SipatOnline.Infrastructure.Tenancy.PeopleLimit.CheckAsync(dbContext, tenantId, users.Count, cancellationToken) is { } full)
        {
            return Result<IReadOnlyList<Guid>>.Failure(full);
        }

        foreach (var user in users)
        {
            user.IsActive = isActive;
            // a deactivated account's open sessions end with it: the new stamp makes their cookies stop being accepted
            if (!isActive)
            {
                user.SecurityStamp = CompanyLevels.NewStamp();
            }
        }

        // who loses the access stops coordinating
        if (!isActive)
        {
            await coordination.RevokeAsync(tenantId, ids, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<IReadOnlyList<Guid>>.Success(users.Select(user => user.Id).ToArray());
    }
}
