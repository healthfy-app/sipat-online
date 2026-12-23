using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfFinanceQueries(PlatformDbContext db) : IFinanceQueries
{
    private static readonly Expression<Func<TenantEntity, FinanceCompany>> ToCompany = item =>
        new FinanceCompany(item.Id, item.Name, (CompanyPlan)item.Plan, item.IsActive, item.IsDemo);

    public async Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken) =>
        await db.Tenants.Companies().AsNoTracking().OrderBy(item => item.Name).Select(ToCompany).ToListAsync(cancellationToken);

    public Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == id).Select(ToCompany).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SiteOrder>> SiteSalesAsync(CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking()
            .Where(item => item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active ||
                (item.Status == (int)SiteOrderStatus.Pending && item.Entry == (int)EntryStatus.Allowed && item.OpenedCompanyId != null))
            .OrderBy(item => item.CreatedAt)
            .Select(EfSiteOrderStore.ToOrder)
            .ToListAsync(cancellationToken);
}
