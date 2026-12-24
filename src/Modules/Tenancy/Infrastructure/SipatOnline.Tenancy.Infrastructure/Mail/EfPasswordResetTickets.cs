using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The link of a forgotten password: the address of the company's portal, the account and the key the Identity module gave
/// it. Both go after the "#", which a browser does not send to any server, so the key stays out of the access logs.
/// </summary>
public sealed class EfPasswordResetTickets(PlatformDbContext db, IAccountPasswords passwords, IPortalAddresses addresses) : IPasswordResetTickets
{
    public const string Page = "/nova-senha";

    public async Task<PasswordResetTicket?> IssueAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await passwords.StartResetAsync(userId) is not { CompanyId: var company } reset) return null;
        var portal = await db.Tenants.AsNoTracking()
            .Where(tenant => tenant.Id == company && tenant.IsActive)
            .Select(tenant => new { tenant.Key, tenant.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (portal is null) return null;

        var link = $"{addresses.Of(portal.Key)}{Page}#u={reset.AccountId:D}&k={Uri.EscapeDataString(reset.Key)}";
        return new PasswordResetTicket(reset.Email, reset.Name, portal.Name, link, (int)reset.ValidFor.TotalMinutes);
    }
}
