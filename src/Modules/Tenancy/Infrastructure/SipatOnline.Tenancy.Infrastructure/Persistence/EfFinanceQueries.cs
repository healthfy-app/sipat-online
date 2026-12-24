using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfFinanceQueries(PlatformDbContext db) : IFinanceQueries
{
    private static readonly Expression<Func<TenantEntity, FinanceCompany>> ToCompany = item =>
        new FinanceCompany(item.Id, item.Name, CompanyCapabilities.PlanOf(item.Plan), item.IsActive, item.IsDemo);

    public async Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken) =>
        await db.Tenants.Companies().AsNoTracking().OrderBy(item => item.Name).Select(ToCompany).ToListAsync(cancellationToken);

    public Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == id).Select(ToCompany).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DirectSale>> DirectSalesAsync(SalesSpan span, CancellationToken cancellationToken)
    {
        var buyers = BoughtSince(span.Since);
        return await db.DirectSales.AsNoTracking()
            .Where(item => !item.Received || (item.Day >= span.From && item.Day <= span.To) || buyers.Contains(item.CompanyId))
            .OrderBy(item => item.Day).ThenBy(item => item.CreatedAt)
            .Select(EfDirectSaleStore.ToSale)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SiteOrder>> SiteSalesAsync(SalesSpan span, CancellationToken cancellationToken)
    {
        var (from, to) = (Brasilia.StartOf(span.From), Brasilia.StartOf(span.To.AddDays(1)));
        var buyers = BoughtSince(span.Since);
        return await SiteSales
            .Where(item => item.Status == (int)SiteOrderStatus.Pending ||
                ((item.PaidAt ?? item.CreatedAt) >= from && (item.PaidAt ?? item.CreatedAt) < to) ||
                (item.OpenedCompanyId != null && buyers.Contains(item.OpenedCompanyId.Value)))
            .OrderBy(item => item.CreatedAt)
            .Select(EfSiteOrderStore.ToOrder)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> YearsAsync(CancellationToken cancellationToken)
    {
        var hours = Brasilia.Offset.TotalHours;
        var byHand = db.DirectSales
            .Where(item => !db.Tenants
                .Any(company => company.IsDemo && company.Id == item.CompanyId))
            .Select(item => item.Day.Year);
        // an order counts on the day it was paid, in Brasília or, of a company that owes it, on the day its boleto falls due
        var onTheSite = SiteSales
            .Where(item => !db.Tenants.Any(company => company.IsDemo && company.Id == item.OpenedCompanyId))
            .Select(item => item.Status == (int)SiteOrderStatus.Pending && item.BoletoDueOn != null
                ? item.BoletoDueOn.Value.Year
                : (item.PaidAt ?? item.CreatedAt).AddHours(hours).Year);
        return await byHand.Union(onTheSite).ToListAsync(cancellationToken);
    }

    /// <summary>The orders that are sales: paid and not given back, or of a company let in before paying, which owes it.</summary>
    private IQueryable<SiteOrderEntity> SiteSales => db.SiteOrders.AsNoTracking()
        .Where(item => item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active ||
            (item.Status == (int)SiteOrderStatus.Pending && item.Entry == (int)EntryStatus.Allowed && item.OpenedCompanyId != null));

    /// <summary>The companies with a sale from that day on, or that still owe one made on the site.</summary>
    private IQueryable<Guid> BoughtSince(DateOnly day)
    {
        var start = Brasilia.StartOf(day);
        return db.DirectSales.Where(item => item.Day >= day).Select(item => item.CompanyId)
            .Concat(SiteSales
                .Where(item => item.OpenedCompanyId != null && (item.Status == (int)SiteOrderStatus.Pending || (item.PaidAt ?? item.CreatedAt) >= start))
                .Select(item => item.OpenedCompanyId!.Value));
    }
}
