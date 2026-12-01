using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>Who administrates, in which company, and how far they reach.</summary>
public sealed record CompanyManager(Guid Tenant, CompanyReach Reach, Guid? User);

/// <summary>
/// The people of a company to whoever administrates some of it: who may be found, and what may be done about them. Who
/// is out of reach is not found; who is above is refused, with the reason.
/// </summary>
public sealed class CompanyPeople(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach reach)
{
    /// <summary>Whoever administrates the company, or at least one unit of it.</summary>
    public async Task<Result<CompanyManager>> ManagerAsync(CancellationToken token)
    {
        var current = await reach.CurrentAsync(token);
        if (!current.Manages) return Failure<CompanyManager>("identity.forbidden", "Você não tem permissão para alterar usuários.");
        return tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<CompanyManager>.Success(new CompanyManager(tenant.Value, current, Guid.TryParse(actor.UserId, out var user) ? user : null))
            : Failure<CompanyManager>("tenant.context.required", "Não foi possível identificar a empresa.");
    }

    /// <summary>The same, only of the whole company: its administrators and the operation.</summary>
    public async Task<Result<CompanyManager>> AdministratorAsync(CancellationToken token)
    {
        var manager = await ManagerAsync(token);
        return !manager.IsSuccess || manager.Value.Reach.WholeCompany ? manager
            : Failure<CompanyManager>("identity.forbidden", "Isso é do administrador da empresa.");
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
            : Result<PlatformIdentityUser>.Failure(Refusal(current, level, me == userId));
    }

    /// <summary>Why someone who was found is not theirs to change.</summary>
    public static DomainError Refusal(CompanyReach reach, CompanyLevel other, bool self) =>
        self ? new DomainError("identity.self", reach.WholeCompany
                ? "A sua própria conta é a SIPAT Online que muda."
                : "A sua própria conta é o administrador da empresa que muda.")
            : reach.Level == CompanyLevel.Coordinator
                ? new DomainError("identity.forbidden", other == CompanyLevel.Coordinator
                    ? "Quem cuida de um coordenador é o administrador da empresa."
                    : "Quem cuida da conta de um administrador é a SIPAT Online.")
                : new DomainError("identity.forbidden", "Só a SIPAT Online muda a conta de um administrador da empresa.");

    private static Result<PlatformIdentityUser> NotFound => Failure<PlatformIdentityUser>("user.not_found", "O colaborador não foi encontrado.");

    private static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));
}
