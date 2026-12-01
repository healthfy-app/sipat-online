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

    Task<UserAccountPage> ListAsync(
        TenantId tenantId,
        int offset,
        int limit,
        CancellationToken cancellationToken);

    Task<UserAccountPage> ListParticipantsAsync(
        TenantId tenantId,
        int offset,
        int limit,
        PeopleScope scope,
        CancellationToken cancellationToken);

    Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken);

    /// <summary>What the account is in the company; null when it is not of it.</summary>
    Task<AccountStanding?> StandingAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken);

    /// <summary>
    /// Whether someone active still administrates the company without <paramref name="leaving"/>. It runs inside the
    /// transaction that takes the person out and holds the company's row until it ends: two administrators leaving at
    /// the same time cannot both see each other staying.
    /// </summary>
    Task<bool> OthersAdministerAsync(TenantId tenantId, UserId leaving, CancellationToken cancellationToken);
}
