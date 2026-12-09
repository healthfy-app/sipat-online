using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The administrator's profile and the access of the accounts, through ASP.NET Identity, which saves the same context.</summary>
public sealed class EfCompanyAccountStore(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users,
    UnitCoordination coordination) : ICompanyAccountStore
{
    public Task<bool> IsAdministratorAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        Administrators(tenantId).AnyAsync(user => user.Id == userId, cancellationToken);

    public Task RevokeCoordinationAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        coordination.RevokeAsync(tenantId.Value, userIds, cancellationToken);

    public async Task<Result<bool>> GiveAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
    {
        // the person was found among the company's people by whoever asks, in the same transaction
        var person = await db.People(tenantId.Value).SingleAsync(user => user.Id == userId, cancellationToken);
        var result = await users.AddToRoleAsync(person, PlatformRoles.ClientAdmin);
        return result.Succeeded ? Result<bool>.Success(true) : Result<bool>.Failure(IdentityErrors.RoleNotGiven);
    }

    public async Task<Result<bool>> TakeAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var administrator = await Administrators(tenantId).SingleAsync(user => user.Id == userId, cancellationToken);
        // an admin from before the rule may not have the participant profile, and would be left without any
        if (!await users.IsInRoleAsync(administrator, PlatformRoles.Participant)
            && !(await users.AddToRoleAsync(administrator, PlatformRoles.Participant)).Succeeded)
            return Result<bool>.Failure(IdentityErrors.RoleNotGiven);
        var result = await users.RemoveFromRoleAsync(administrator, PlatformRoles.ClientAdmin);
        // the sessions that still carry the administrator's profile end
        if (result.Succeeded) result = await users.UpdateSecurityStampAsync(administrator);
        return result.Succeeded ? Result<bool>.Success(true) : Result<bool>.Failure(IdentityErrors.RoleNotChanged);
    }

    public async Task<IReadOnlyList<Guid>> DeactivateAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var accounts = await db.Users
            .Where(user => user.TenantId == tenantId.Value && user.IsActive && userIds.Contains(user.Id))
            .ToListAsync(cancellationToken);
        foreach (var account in accounts)
        {
            account.IsActive = false;
            // their open sessions end with the access
            account.SecurityStamp = CompanyLevels.NewStamp();
        }
        await coordination.RevokeAsync(tenantId.Value, userIds, cancellationToken);
        return accounts.Select(account => account.Id).ToArray();
    }

    /// <summary>The administrators of the company, with or without the participant profile (one from before the rule may lack it).</summary>
    private IQueryable<PlatformIdentityUser> Administrators(TenantId tenantId) =>
        db.Users.Where(user => user.TenantId == tenantId.Value).OnlyAdministrators(db);
}
