using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// Makes an account in a company, the same way whoever asks: its administrator, the operation, or what opens a company
/// with it. The account, its lines in the history and the days of the trainings already live are one transaction (the
/// one of whoever asks, when they opened it): all of it stays, or none does.
/// </summary>
public sealed class AccountProvisioning(
    IUserAccountStore store,
    IParticipantArrival arrival,
    AuditedChange audited,
    AuditLines lines,
    TimeProvider clock)
{
    /// <param name="made">How the history says the account was made; null when it only says what was given with it.</param>
    public async Task<Result<User>> ProvisionAsync(
        TenantId tenantId, ProvisionUserRequest account, string? made, CancellationToken cancellationToken)
    {
        var user = User.Create(tenantId, account.LoginIdentifier, account.DisplayName, clock.GetUtcNow());
        if (!user.IsSuccess) return user;

        return await audited.RunAsync(
            token => CreateAsync(user.Value, account, token),
            created => Actions(made, account.Role).Select(action => lines.Account(tenantId, action, created.Id.Value)).ToArray(),
            cancellationToken);
    }

    private async Task<Result<User>> CreateAsync(User user, ProvisionUserRequest account, CancellationToken cancellationToken)
    {
        var created = await store.CreateAsync(user, account.InitialPassword, account.Role, cancellationToken);
        // someone who arrives while a training is live starts with its days already there
        if (created.IsSuccess) await arrival.ArrivedAsync(user.TenantId, [user.Id], cancellationToken);
        return created;
    }

    /// <summary>How it was made and, when it is given more than a collaborator has, what it was given.</summary>
    private static IEnumerable<string> Actions(string? made, string role)
    {
        if (made is not null) yield return made;
        if (role != PlatformRoles.Participant)
            yield return role == PlatformRoles.PartnerManager ? UserAuditActions.PartnerManagementGiven : UserAuditActions.LevelGiven;
    }
}
