using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The link of a forgotten password: the address of the company's portal, the account and ASP.NET Identity's password-reset
/// token. Both go after the "#", which a browser does not send to any server, so the key stays out of the access logs.
/// </summary>
public sealed class EfPasswordResetTickets(PlatformDbContext db, UserManager<PlatformIdentityUser> users, IPortalAddresses addresses,
    IOptions<PasswordRecoveryOptions> options) : IPasswordResetTickets
{
    public const string Page = "/nova-senha";

    public async Task<PasswordResetTicket?> IssueAsync(Guid userId, CancellationToken cancellationToken)
    {
        // the queue runs with no company of its own: the account says which one it is of
        var user = await users.FindByIdAsync(userId.ToString("D"));
        if (user is not { IsActive: true, TenantId: { } company } || RecoveryAddress.Of(user.Email, user.EmployeeIdentifier) is not { } address) return null;
        var portal = await db.Tenants.AsNoTracking()
            .Where(tenant => tenant.Id == company && tenant.IsActive)
            .Select(tenant => new { tenant.Key, tenant.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (portal is null) return null;

        var key = await users.GeneratePasswordResetTokenAsync(user);
        var link = $"{addresses.Of(portal.Key)}{Page}#u={user.Id:D}&k={Uri.EscapeDataString(key)}";
        return new PasswordResetTicket(address, user.DisplayName, portal.Name, link, (int)options.Value.LinkLifetime.TotalMinutes);
    }
}
