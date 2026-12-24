using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfWaitingOrders(PlatformDbContext db) : IWaitingOrders
{
    public async Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking()
            .Where(order => (order.Status == (int)SiteOrderStatus.Pending || order.Status == (int)SiteOrderStatus.Paid) &&
                order.Method != (int)PaymentMethod.Boleto && order.ChargeId != null && order.ChargeUntil >= since)
            .OrderByDescending(order => order.ChargeUntil).Take(take).Select(order => order.ChargeId!).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> BoletosAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking()
            .Where(order => (order.Status == (int)SiteOrderStatus.Pending || (order.PaidByHand && order.Status != (int)SiteOrderStatus.Refunded)) &&
                order.Method == (int)PaymentMethod.Boleto && order.ChargeId != null && order.ChargeUntil >= since)
            .OrderByDescending(order => order.ChargeUntil).Take(take).Select(order => order.ChargeId!).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> UnsettledAsync(IReadOnlyList<string> charges, CancellationToken cancellationToken)
    {
        if (charges.Count == 0) return charges;
        var settled = await db.SiteOrders.AsNoTracking()
            .Where(order => order.ChargeId != null && charges.Contains(order.ChargeId) && order.Status != (int)SiteOrderStatus.Pending && !order.PaidByHand)
            .Select(order => order.ChargeId!).ToListAsync(cancellationToken);
        return [.. charges.Except(settled, StringComparer.Ordinal)];
    }
}
