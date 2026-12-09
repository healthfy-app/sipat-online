using SipatOnline.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Queries;

public sealed class EfSessionQueries(UserManager<PlatformIdentityUser> userManager, UnitCoordination coordination) : ISessionQueries
{
    public async Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString("D"));
        return user is null
            ? null
            : new SessionAccount(
                user.Id,
                user.EmployeeIdentifier,
                user.DisplayName,
                user.TenantId,
                user.IsActive,
                [.. await userManager.GetRolesAsync(user)]);
    }

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        coordination.UnitsOfAsync(tenantId.Value, userId, cancellationToken);
}
