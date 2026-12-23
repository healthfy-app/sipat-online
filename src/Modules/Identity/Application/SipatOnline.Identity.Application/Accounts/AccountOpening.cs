using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// An account made together with what it takes care of: the administrator of a company being opened, or a manager of a
/// partner. It runs in the transaction of who asks, so neither stays without the other.
/// </summary>
public sealed class AccountOpening(IUserAccountStore store, UserJournal journal, ICurrentActor actor, TimeProvider clock)
{
    public async Task<Result<Guid>> OpenAsync(
        TenantId tenantId, string? login, string? name, string? password, string role, CancellationToken cancellationToken)
    {
        var user = User.Create(tenantId, login, name, clock.GetUtcNow());
        if (!user.IsSuccess) return user.Error;
        if (string.IsNullOrEmpty(password)) return IdentityErrors.OpeningIncomplete;
        var created = await store.CreateAsync(user.Value, password, role, cancellationToken);
        if (!created.IsSuccess) return created.Error;
        var userId = created.Value.Id.Value;
        // the history of the company starts with who was given it
        await journal.WriteAsync(actor.UserId ?? AuditActors.System, tenantId, UserAuditActions.LevelGiven, userId, cancellationToken);
        return Result<Guid>.Success(userId);
    }
}
