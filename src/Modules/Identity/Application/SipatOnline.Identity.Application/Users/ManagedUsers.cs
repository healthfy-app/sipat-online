using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// The accounts whoever asks may change: found when within their reach, refused with the reason when above it, and saved
/// with their line in the history.
/// </summary>
public sealed class ManagedUsers(UserAccess access, IUserAccountStore store, UserJournal journal)
{
    /// <summary>The account, when whoever asks may do what they need about it: not found when it is out of reach, refused when it is above.</summary>
    public async Task<Result<ManagedUser>> FindAsync(UserId userId, AccountPower need, CancellationToken cancellationToken)
    {
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages) return Result<ManagedUser>.Failure(IdentityErrors.CannotChangeUsers);
        var company = access.Company();
        if (!company.IsSuccess) return Result<ManagedUser>.Failure(company.Error);

        var user = await store.FindAsync(company.Value, userId, cancellationToken);
        var standing = user is null ? null : await store.StandingAsync(company.Value, userId, cancellationToken);
        var self = access.Me == userId.Value;
        var power = standing is null ? AccountPower.None : reach.Over(standing.Level, standing.UnitId, self);
        if (user is null || standing is null || power == AccountPower.None)
            return Result<ManagedUser>.Failure(IdentityErrors.UserNotFound);
        if (power < need)
            return Result<ManagedUser>.Failure(self ? IdentityErrors.OwnAccess
                : standing.Level == CompanyLevel.Administrator ? IdentityErrors.AdministratorAccount
                : IdentityErrors.CoordinatorAccount);
        return Result<ManagedUser>.Success(new ManagedUser(user, company.Value, standing.Level));
    }

    /// <summary>Saves the change with its line in the history, in the transaction the caller opened. A refusal of the store saves nothing.</summary>
    public async Task<Result<User>> SaveAsync(
        ManagedUser managed,
        string action,
        IApplicationTransaction transaction,
        CancellationToken cancellationToken)
    {
        var actor = access.Actor();
        if (!actor.IsSuccess) return Result<User>.Failure(actor.Error);
        var updated = await store.UpdateAsync(managed.User, cancellationToken);
        return updated.IsSuccess ? await RecordAsync(managed, action, transaction, cancellationToken) : updated;
    }

    /// <summary>Writes the line in the history of a change already made in the transaction the caller opened, and commits it.</summary>
    public async Task<Result<User>> RecordAsync(
        ManagedUser managed,
        string action,
        IApplicationTransaction transaction,
        CancellationToken cancellationToken)
    {
        var actor = access.Actor();
        if (!actor.IsSuccess) return Result<User>.Failure(actor.Error);
        await journal.WriteAsync(actor.Value, managed.TenantId, action, managed.User.Id.Value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<User>.Success(managed.User);
    }
}
