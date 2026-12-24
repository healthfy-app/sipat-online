using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// How far whoever is asking reaches. The session says who may have something to administrate; which units a coordinator
/// has is read in each request, by key, so what is taken from them is taken at once. Nobody else pays for it.
/// </summary>
public sealed class EfCompanyReach(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor) : ICompanyReach
{
    private CompanyReach? current;

    public async ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken) => current ??= await ReadAsync(cancellationToken);

    private async Task<CompanyReach> ReadAsync(CancellationToken cancellationToken)
    {
        if (actor.IsInRole(PlatformRoles.PlatformOperator)) return CompanyReach.Operation;
        // the manager of a partner reaches the whole company, its administrators only to see; the routes are PartnerAllowList's
        if (actor.IsInRole(PlatformRoles.ActingPartner)) return CompanyReach.PartnerManager;
        if (actor.IsInRole(PlatformRoles.ClientAdmin)) return CompanyReach.Administrator;
        if (!actor.IsInRole(PlatformRoles.Coordinator) ||
            tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var user))
            return CompanyReach.Collaborator;
        return CompanyReach.Coordinator(await db.UnitCoordinators.AsNoTracking().OfCompany(tenant.Value)
            .Where(item => item.UserId == user)
            .Select(item => item.UnitId).ToListAsync(cancellationToken));
    }
}
