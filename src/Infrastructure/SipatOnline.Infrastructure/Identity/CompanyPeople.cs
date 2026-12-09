using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>Who administrates, in which company, and how far they reach.</summary>
public sealed record CompanyManager(Guid Tenant, CompanyReach Reach, Guid? User);

/// <summary>
/// The people of a company to whoever administrates some of it: who may be found, and what may be done about them. Who
/// is out of reach is not found; who is above is refused, with the reason. The rules and their messages are Identity's
/// (<see cref="IdentityErrors"/>); this keeps them for the services that still change the tracked account (phase 3b).
/// </summary>
public sealed class CompanyPeople(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach reach)
{
    /// <summary>Whoever administrates the company, or at least one unit of it.</summary>
    public async Task<Result<CompanyManager>> ManagerAsync(CancellationToken token)
    {
        var current = await reach.CurrentAsync(token);
        if (!current.Manages) return Result<CompanyManager>.Failure(IdentityErrors.CannotChangeUsers);
        return tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<CompanyManager>.Success(new CompanyManager(tenant.Value, current, Guid.TryParse(actor.UserId, out var user) ? user : null))
            : Result<CompanyManager>.Failure(IdentityErrors.CompanyRequired);
    }

    /// <summary>The same, only of the whole company: its administrators and the operation.</summary>
    public async Task<Result<CompanyManager>> AdministratorAsync(CancellationToken token)
    {
        var manager = await ManagerAsync(token);
        return !manager.IsSuccess || manager.Value.Reach.WholeCompany ? manager
            : Result<CompanyManager>.Failure(IdentityErrors.CompanyAdministratorOnly);
    }

    /// <summary>Someone of the company, tracked for update, when whoever asks may do what they need about them.</summary>
    public async Task<Result<PlatformIdentityUser>> FindAsync(Guid userId, AccountPower need, CancellationToken token)
    {
        var manager = await ManagerAsync(token);
        if (!manager.IsSuccess) return Result<PlatformIdentityUser>.Failure(manager.Error);
        var (tenant, current, me) = manager.Value;
        var user = await db.People(tenant).SingleOrDefaultAsync(item => item.Id == userId, token);
        if (user is null) return NotFound;
        var level = (await CompanyLevels.OfAsync(db, tenant, [userId], token)).GetValueOrDefault(userId);
        var power = current.Over(level, user.UnitId, me == userId);
        return power >= need ? Result<PlatformIdentityUser>.Success(user)
            : power == AccountPower.None ? NotFound
            : Result<PlatformIdentityUser>.Failure(IdentityErrors.Refusal(current, level, me == userId));
    }

    private static Result<PlatformIdentityUser> NotFound => Result<PlatformIdentityUser>.Failure(IdentityErrors.CollaboratorNotFound);
}
