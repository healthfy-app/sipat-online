using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

public interface IUserAccountStore
{
    Task<Result<User>> CreateAsync(
        User user,
        string initialPassword,
        string role,
        CancellationToken cancellationToken);

    Task<User?> FindAsync(
        TenantId tenantId,
        UserId userId,
        CancellationToken cancellationToken);

    /// <summary>The people of the company within the scope, by name.</summary>
    Task<Page<ListedAccount>> ListParticipantsAsync(
        TenantId tenantId,
        PageRequest page,
        PeopleScope scope,
        CancellationToken cancellationToken);

    Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken);

    /// <summary>What the account is in the company; null when it is not of it.</summary>
    Task<AccountStanding?> StandingAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken);
}
