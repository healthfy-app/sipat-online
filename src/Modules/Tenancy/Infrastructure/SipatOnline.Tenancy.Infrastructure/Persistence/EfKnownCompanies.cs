using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The paid orders and their companies, read together in one query, whatever the number of CNPJs asked.</summary>
public sealed class EfKnownCompanies(PlatformDbContext db) : IKnownCompanies
{
    public async Task<IReadOnlyList<KnownOrder>> OfAsync(IReadOnlyCollection<string> cnpjs, CancellationToken cancellationToken) =>
        await (from order in db.SiteOrders.AsNoTracking()
               join company in db.Tenants.AsNoTracking() on order.OpenedCompanyId equals (Guid?)company.Id
               where cnpjs.Contains(order.Cnpj) && (order.Status == (int)SiteOrderStatus.Paid || order.Status == (int)SiteOrderStatus.Active) &&
                   company.IsActive && !company.IsDemo
               select new KnownOrder(order.Id, order.Cnpj, order.CreatedAt, new KnownCompany(company.Id, company.Name)))
            .ToListAsync(cancellationToken);
}
