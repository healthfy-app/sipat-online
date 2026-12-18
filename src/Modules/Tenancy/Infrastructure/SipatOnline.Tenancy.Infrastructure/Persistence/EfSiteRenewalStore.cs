using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The renewals are columns of the orders themselves; what a renewal keeps is changed by one update that the database decides.</summary>
public sealed class EfSiteRenewalStore(PlatformDbContext db) : ISiteRenewalStore
{
    public Task<SiteOrder?> LastOfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.SiteOrders.AsNoTracking().Where(item => item.OpenedCompanyId == companyId)
            .OrderByDescending(item => item.CreatedAt).Select(EfSiteOrderStore.ToOrder).FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> KeepPreviousAsync(Guid id, DateOnly? accessUntil, CompanyPlan plan, int? people, DateOnly renewedUntil, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.RenewsCompanyId != null && item.PreviousPlan == null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.PreviousAccessUntil, accessUntil)
            .SetProperty(item => item.PreviousPlan, (int?)(int)plan)
            .SetProperty(item => item.PreviousPeople, people)
            .SetProperty(item => item.RenewedAccessUntil, renewedUntil), cancellationToken) == 1;

    public async Task<bool> ForgetPreviousAsync(Guid id, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.PreviousPlan != null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.PreviousAccessUntil, (DateOnly?)null)
            .SetProperty(item => item.PreviousPlan, (int?)null)
            .SetProperty(item => item.PreviousPeople, (int?)null)
            .SetProperty(item => item.RenewedAccessUntil, (DateOnly?)null), cancellationToken) == 1;

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
