using SipatOnline.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Queries;

public sealed class EfSessionQueries(UserManager<PlatformIdentityUser> userManager, UnitCoordination coordination) : ISessionQueries
{
    public async Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
        await Of(await userManager.FindByIdAsync(userId.ToString("D")));

    public async Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken)
    {
        var identifier = LoginIdentifier.Create(loginIdentifier);
        if (!identifier.IsSuccess || tenantId.IsEmpty) return null;
        return await Of(await userManager.Users.SingleOrDefaultAsync(
            account => account.TenantId == tenantId.Value && account.NormalizedEmployeeIdentifier == identifier.Value.NormalizedValue,
            cancellationToken));
    }

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        coordination.UnitsOfAsync(tenantId.Value, userId, cancellationToken);

    private async Task<SessionAccount?> Of(PlatformIdentityUser? user) =>
        user is null
            ? null
            : new SessionAccount(
                user.Id,
                user.EmployeeIdentifier,
                user.DisplayName,
                user.TenantId,
                user.IsActive,
                [.. await userManager.GetRolesAsync(user)]);
}
