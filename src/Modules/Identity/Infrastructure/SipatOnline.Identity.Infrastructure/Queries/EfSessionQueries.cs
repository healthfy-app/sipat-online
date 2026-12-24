using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>
/// The account of a session in one read, untracked, with its roles: the first call of every page, so it brings only what
/// the session says (never the password nor the stamps).
/// </summary>
public sealed class EfSessionQueries(PlatformDbContext db) : ISessionQueries
{
    public Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
        Of(db.Users.Where(account => account.Id == userId), cancellationToken);

    public async Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken)
    {
        var identifier = LoginIdentifier.Create(loginIdentifier);
        if (!identifier.IsSuccess || tenantId.IsEmpty) return null;
        var normalized = identifier.Value.NormalizedValue;
        return await Of(db.Users.OfCompany(tenantId.Value).Where(account => account.NormalizedEmployeeIdentifier == normalized), cancellationToken);
    }

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        db.UnitsOfAsync(tenantId, userId, cancellationToken);

    private async Task<SessionAccount?> Of(IQueryable<PlatformIdentityUser> accounts, CancellationToken cancellationToken)
    {
        var user = await accounts.AsNoTracking()
            .Select(account => new
            {
                account.Id,
                account.EmployeeIdentifier,
                account.DisplayName,
                account.TenantId,
                account.IsActive,
                Roles = db.UserRoles.Where(link => link.UserId == account.Id)
                    .Join(db.Roles, link => link.RoleId, role => role.Id, (_, role) => role.Name).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        return user is null
            ? null
            : new SessionAccount(user.Id, user.EmployeeIdentifier, user.DisplayName, user.TenantId is { } company ? new TenantId(company) : null,
                user.IsActive, [.. user.Roles.OfType<string>()]);
    }
}
