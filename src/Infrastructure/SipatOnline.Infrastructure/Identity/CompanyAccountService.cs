using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>Someone who was not deleted, and why.</summary>
public sealed record KeptAccount(Guid Id, string Name, string Reason);

public sealed record DeletedAccounts(int Deleted, IReadOnlyList<KeptAccount> Kept);

/// <summary>
/// What changes the account itself: a collaborator who starts administrating the company (or stops), and deleting
/// accounts for good. The company's main administrator (SuperAdmin) is never touched here.
/// </summary>
public sealed class CompanyAccountService(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users,
    ITenantContext tenantContext,
    ICurrentActor actor,
    IAuditTrail audit,
    TimeProvider clock)
{
    public const int MaximumDeletion = 5_000;
    private static readonly string ClientAdmin = PlatformRoles.ClientAdmin.ToUpperInvariant();
    private static readonly string SuperAdmin = PlatformRoles.SuperAdmin.ToUpperInvariant();
    private static readonly string Participant = PlatformRoles.Participant.ToUpperInvariant();

    /// <summary>The same account, password and progress; only what it may do changes.</summary>
    public async Task<Result<bool>> PromoteAsync(Guid userId, CancellationToken token)
    {
        var guard = CheckAppoints();
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockCompanyAsync(guard.Value, token);
        var found = await EmployeeCredentialService.FindParticipantAsync(db, tenantContext, actor, userId, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        if (!found.Value.IsActive)
            return Failure<bool>("user.inactive", "Esta pessoa está inativa. Reative o acesso antes de torná-la administradora.");

        // the audit goes in the same save as the change
        await WriteAuditAsync("identity.user.promoted_to_admin", userId, token);
        var result = await users.AddToRoleAsync(found.Value, PlatformRoles.ClientAdmin);
        if (!result.Succeeded) return Failure<bool>("identity.role.assignment_failed", "Não foi possível atribuir o perfil.");
        await transaction.CommitAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>Back to being a collaborator, taking a place of the company's limit again.</summary>
    public async Task<Result<bool>> DemoteAsync(Guid userId, CancellationToken token)
    {
        var guard = CheckAppoints();
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        if (IsActor(userId)) return Failure<bool>("identity.self", "Você não pode remover a sua própria administração.");
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockCompanyAsync(guard.Value, token);
        var admin = await FindAdminAsync(guard.Value, userId, token);
        if (!admin.IsSuccess) return Result<bool>.Failure(admin.Error);
        if (await IsLastAdminAsync(guard.Value, [userId], token)) return LastAdmin<bool>();
        if (admin.Value.IsActive && await PeopleLimit.CheckAsync(db, guard.Value, 1, token) is { } full) return Result<bool>.Failure(full);

        await WriteAuditAsync("identity.user.admin_removed", userId, token);
        // an admin from before the rule may not have the participant profile, and would be left without any
        if (!await users.IsInRoleAsync(admin.Value, PlatformRoles.Participant)
            && !(await users.AddToRoleAsync(admin.Value, PlatformRoles.Participant)).Succeeded)
            return Failure<bool>("identity.role.assignment_failed", "Não foi possível atribuir o perfil.");
        var result = await users.RemoveFromRoleAsync(admin.Value, PlatformRoles.ClientAdmin);
        // the sessions that still carry the administrator's profile end
        if (result.Succeeded) result = await users.UpdateSecurityStampAsync(admin.Value);
        if (!result.Succeeded) return Failure<bool>("identity.role.assignment_failed", "Não foi possível alterar o perfil.");
        await transaction.CommitAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Deletes the accounts and what is only theirs (progress, answers, likes, picture, signup). What they wrote in the
    /// chat and in the comments stays without their name. Someone with a certificate stays: it is the proof that the
    /// training was taken; so does someone with an open report against them. Those are returned, with the reason.
    /// </summary>
    public async Task<Result<DeletedAccounts>> DeleteAsync(IReadOnlyCollection<Guid>? userIds, CancellationToken token)
    {
        var guard = EmployeeCredentialService.CheckManager(tenantContext, actor);
        if (!guard.IsSuccess) return Result<DeletedAccounts>.Failure(guard.Error);
        var tenant = guard.Value;
        var asked = (userIds ?? []).Distinct().ToArray();
        if (asked.Length is 0 or > MaximumDeletion)
            return Failure<DeletedAccounts>("identity.users.deletion_size", $"Escolha de 1 a {MaximumDeletion} pessoas para excluir.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockCompanyAsync(tenant, token);
        var people = await db.Users.AsNoTracking().Where(user => user.TenantId == tenant && asked.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                Admin = db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == ClientAdmin)),
                Main = db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == SuperAdmin)),
                Takes = db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Participant))
            }).ToListAsync(token);
        var certified = (await db.ParticipationCertificates.AsNoTracking()
            .Where(item => item.TenantId == tenant && !item.IsDemonstration && asked.Contains(item.ParticipantId))
            .Select(item => item.ParticipantId).Distinct().ToListAsync(token)).ToHashSet();
        var reported = (await db.ChatReports.AsNoTracking()
                .Where(report => report.TenantId == tenant && report.ResolvedAt == null)
                .Join(db.ChatMessages, report => report.MessageId, message => message.Id, (report, message) => message.AuthorId)
                .Where(author => asked.Contains(author)).ToListAsync(token))
            .Concat(await db.VideoCommentReports.AsNoTracking()
                .Where(report => report.TenantId == tenant && report.ResolvedAt == null)
                .Join(db.VideoComments, report => report.CommentId, comment => comment.Id, (report, comment) => comment.AuthorId)
                .Where(author => asked.Contains(author)).ToListAsync(token)).ToHashSet();

        var appoints = CheckAppoints().IsSuccess;
        var kept = new List<KeptAccount>();
        var going = new List<Guid>();
        foreach (var person in people)
        {
            var reason = IsActor(person.Id) ? "É a sua própria conta."
                : person.Main ? "É o administrador principal da empresa."
                : person.Admin && !appoints ? "É um administrador da empresa."
                : !person.Admin && !person.Takes ? "Não é um colaborador."
                : certified.Contains(person.Id) ? "Tem certificado emitido, que é a prova do treinamento. Inative o acesso."
                : reported.Contains(person.Id) ? "Tem denúncia em aberto na moderação."
                : null;
            if (reason is null) going.Add(person.Id);
            else kept.Add(new KeptAccount(person.Id, person.DisplayName, reason));
        }

        if (going.Count == 0) return Result<DeletedAccounts>.Success(new DeletedAccounts(0, kept));
        var admins = people.Where(person => person.Admin && going.Contains(person.Id)).Select(person => person.Id).ToArray();
        if (admins.Length > 0 && await IsLastAdminAsync(tenant, admins, token)) return LastAdmin<DeletedAccounts>();

        await db.PlaybackGrants.Where(item => going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.PlaybackQualitySessions.Where(item => item.TenantId == tenant && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.LearningActivityOutcomes.Where(item => item.TenantId == tenant && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.GameQuestionAnswers.Where(item => item.TenantId == tenant && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.ParticipationCertificates.Where(item => item.TenantId == tenant && item.IsDemonstration && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.LearningProgress.Where(item => item.TenantId == tenant && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.LearningAssignments.Where(item => item.TenantId == tenant && going.Contains(item.ParticipantId)).ExecuteDeleteAsync(token);
        await db.VideoLikes.Where(item => item.TenantId == tenant && going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        await db.CommentLikes.Where(item => item.TenantId == tenant && going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        await db.ChatReads.Where(item => item.TenantId == tenant && going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        await db.ChatAcceptances.Where(item => item.TenantId == tenant && going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        await db.ChatMutes.Where(item => item.TenantId == tenant && going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        await db.UserPictures.Where(item => going.Contains(item.UserId)).ExecuteDeleteAsync(token);
        // the line of the HR list goes too: left open, the person deleted could let themselves in again
        await db.SignupRequests.Where(item => item.TenantId == tenant && item.UserId != null && going.Contains(item.UserId.Value)).ExecuteDeleteAsync(token);
        await db.SignupRoster.Where(item => item.TenantId == tenant && item.UserId != null && going.Contains(item.UserId.Value)).ExecuteDeleteAsync(token);
        // the profiles, claims and tokens go with the account (cascade)
        var deleted = await db.Users.Where(user => user.TenantId == tenant && going.Contains(user.Id)).ExecuteDeleteAsync(token);
        foreach (var id in going) await WriteAuditAsync("identity.user.deleted", id, token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<DeletedAccounts>.Success(new DeletedAccounts(deleted, kept));
    }

    /// <summary>Who may choose the administrators: the company's main one and the operation, as when creating them.</summary>
    private Result<Guid> CheckAppoints()
    {
        var guard = EmployeeCredentialService.CheckManager(tenantContext, actor);
        if (!guard.IsSuccess) return guard;
        return actor.IsInRole(PlatformRoles.SuperAdmin) || actor.IsInRole(PlatformRoles.PlatformOperator)
            ? guard
            : Failure<Guid>("identity.role.assignment_forbidden", "Só o administrador principal da empresa e a SIPAT Online escolhem os administradores.");
    }

    private async Task<Result<PlatformIdentityUser>> FindAdminAsync(Guid tenant, Guid userId, CancellationToken token)
    {
        var admin = await db.Users.SingleOrDefaultAsync(user => user.Id == userId && user.TenantId == tenant &&
            db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == ClientAdmin)) &&
            !db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == SuperAdmin)), token);
        return admin is null
            ? Failure<PlatformIdentityUser>("user.not_found", "O administrador não foi encontrado.")
            : Result<PlatformIdentityUser>.Success(admin);
    }

    /// <summary>Whether nobody active would be left to administrate the company without these people.</summary>
    private async Task<bool> IsLastAdminAsync(Guid tenant, Guid[] leaving, CancellationToken token) =>
        !await db.Users.AnyAsync(user => user.TenantId == tenant && user.IsActive && !leaving.Contains(user.Id) &&
            db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId &&
                (role.NormalizedName == ClientAdmin || role.NormalizedName == SuperAdmin))), token);

    /// <summary>One change of administrators at a time in the company: two at once could leave it without any.</summary>
    private Task LockCompanyAsync(Guid tenant, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenant} FOR UPDATE""", token);

    private bool IsActor(Guid userId) => Guid.TryParse(actor.UserId, out var id) && id == userId;

    private Task WriteAuditAsync(string action, Guid userId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "user", userId.ToString("D"), clock.GetUtcNow()), token);

    private static Result<T> LastAdmin<T>() where T : notnull =>
        Failure<T>("identity.admin.last", "A empresa ficaria sem nenhum administrador ativo. Escolha outro administrador antes.");

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
