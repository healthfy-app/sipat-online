using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfWaitingOrders(PlatformDbContext db) : IWaitingOrders
{
    public async Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking()
            .Where(order => order.Status == (int)SiteOrderStatus.Pending && order.ChargeId != null && order.CreatedAt >= since)
            .OrderByDescending(order => order.CreatedAt).Take(take).Select(order => order.ChargeId!).ToListAsync(cancellationToken);
}
