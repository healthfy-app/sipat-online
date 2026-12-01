using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>Someone left as they were, and why.</summary>
public sealed record KeptAccount(Guid Id, string Name, string Reason);

public sealed record DeletedAccounts(int Deleted, IReadOnlyList<KeptAccount> Kept);

/// <summary>
/// What changes the account itself: a collaborator who starts administrating the company (or stops), which only the
/// operation decides, and taking accounts out of it. The company never stays without an active administrator.
/// </summary>
public sealed class CompanyAccountService(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users,
    CompanyPeople people,
    UnitCoordination coordination,
    ITenantContext tenantContext,
    ICurrentActor actor,
    IAuditTrail audit,
    TimeProvider clock)
{
    public const int MaximumDeletion = 5_000;

    /// <summary>The same account, password and progress; only what it may do changes. Whoever coordinated stops: they reach everything.</summary>
    public async Task<Result<bool>> PromoteAsync(Guid userId, CancellationToken token)
    {
        var guard = await AppointsAsync(token);
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await CompanyLevels.LockCompanyAsync(db, guard.Value.Tenant, token);
        var found = await people.FindAsync(userId, AccountPower.Account, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        if (!found.Value.IsActive)
            return Failure<bool>("user.inactive", "Esta pessoa está inativa. Reative o acesso antes de torná-la administradora.");
        if (await users.IsInRoleAsync(found.Value, PlatformRoles.ClientAdmin))
            return Failure<bool>("identity.admin.already", "Esta pessoa já é administradora da empresa.");

        // the audit goes in the same save as the change
        await coordination.RevokeAsync(guard.Value.Tenant, [userId], token);
        await WriteAuditAsync("identity.user.promoted_to_admin", userId, token);
        var result = await users.AddToRoleAsync(found.Value, PlatformRoles.ClientAdmin);
        if (!result.Succeeded) return Failure<bool>("identity.role.assignment_failed", "Não foi possível atribuir o perfil.");
        await transaction.CommitAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>Back to being a collaborator.</summary>
    public async Task<Result<bool>> DemoteAsync(Guid userId, CancellationToken token)
    {
        var guard = await AppointsAsync(token);
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        var tenant = guard.Value.Tenant;
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await CompanyLevels.LockCompanyAsync(db, tenant, token);
        var admin = await db.Users.Where(user => user.TenantId == tenant).OnlyAdministrators(db).SingleOrDefaultAsync(user => user.Id == userId, token);
        if (admin is null) return Failure<bool>("user.not_found", "O administrador não foi encontrado.");
        if (!await CompanyLevels.OthersAdministerAsync(db, tenant, [userId], token)) return LastAdmin<bool>();

        await WriteAuditAsync("identity.user.admin_removed", userId, token);
        // an admin from before the rule may not have the participant profile, and would be left without any
        if (!await users.IsInRoleAsync(admin, PlatformRoles.Participant)
            && !(await users.AddToRoleAsync(admin, PlatformRoles.Participant)).Succeeded)
            return Failure<bool>("identity.role.assignment_failed", "Não foi possível atribuir o perfil.");
        var result = await users.RemoveFromRoleAsync(admin, PlatformRoles.ClientAdmin);
        // the sessions that still carry the administrator's profile end
        if (result.Succeeded) result = await users.UpdateSecurityStampAsync(admin);
        if (!result.Succeeded) return Failure<bool>("identity.role.assignment_failed", "Não foi possível alterar o perfil.");
        await transaction.CommitAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Takes the people out of the company: they lose the access, leave the lists and give their place back. Nothing is
    /// erased (progress, certificates and what they wrote stay) and the access can be given back. Who cannot be taken
    /// out comes back with the reason; who is out of reach is not even said to exist.
    /// </summary>
    public async Task<Result<DeletedAccounts>> DeleteAsync(IReadOnlyCollection<Guid>? userIds, CancellationToken token)
    {
        var guard = await people.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<DeletedAccounts>.Failure(guard.Error);
        var (tenant, reach, me) = guard.Value;
        var asked = (userIds ?? []).Distinct().ToArray();
        if (asked.Length is 0 or > MaximumDeletion)
            return Failure<DeletedAccounts>("identity.users.deletion_size", $"Escolha de 1 a {MaximumDeletion} pessoas para excluir.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await CompanyLevels.LockCompanyAsync(db, tenant, token);
        var found = await db.People(tenant).AsNoTracking().Where(user => asked.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.UnitId }).ToListAsync(token);
        var levels = await CompanyLevels.OfAsync(db, tenant, asked, token);
        var kept = new List<KeptAccount>();
        var going = new List<Guid>();
        foreach (var person in found)
        {
            var level = levels.GetValueOrDefault(person.Id);
            var power = reach.Over(level, person.UnitId, person.Id == me);
            if (power == AccountPower.Account) going.Add(person.Id);
            else if (power != AccountPower.None)
                kept.Add(new KeptAccount(person.Id, person.DisplayName, person.Id == me ? "É a sua própria conta."
                    : level == CompanyLevel.Administrator ? "É um administrador da empresa." : "É um coordenador."));
        }

        if (going.Count == 0) return Result<DeletedAccounts>.Success(new DeletedAccounts(0, kept));
        var admins = going.Where(id => levels.GetValueOrDefault(id) == CompanyLevel.Administrator).ToArray();
        if (admins.Length > 0 && !await CompanyLevels.OthersAdministerAsync(db, tenant, admins, token)) return LastAdmin<DeletedAccounts>();

        var accounts = await db.Users.Where(user => user.TenantId == tenant && user.IsActive && going.Contains(user.Id)).ToListAsync(token);
        foreach (var account in accounts)
        {
            account.IsActive = false;
            // their open sessions end with the access
            account.SecurityStamp = CompanyLevels.NewStamp();
        }

        await coordination.RevokeAsync(tenant, going, token);
        foreach (var account in accounts) await WriteAuditAsync("identity.user.deleted", account.Id, token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<DeletedAccounts>.Success(new DeletedAccounts(accounts.Count, kept));
    }

    /// <summary>Who chooses the administrators of a company: the operation.</summary>
    private async Task<Result<CompanyManager>> AppointsAsync(CancellationToken token)
    {
        var guard = await people.ManagerAsync(token);
        return !guard.IsSuccess || guard.Value.Reach.Level == CompanyLevel.Operation ? guard
            : Failure<CompanyManager>("identity.role.assignment_forbidden", "Só a SIPAT Online escolhe os administradores da empresa.");
    }

    private Task WriteAuditAsync(string action, Guid userId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "user", userId.ToString("D"), clock.GetUtcNow()), token);

    private static Result<T> LastAdmin<T>() where T : notnull =>
        Failure<T>("identity.admin.last", "A empresa ficaria sem nenhum administrador ativo. Escolha outro administrador antes.");

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
