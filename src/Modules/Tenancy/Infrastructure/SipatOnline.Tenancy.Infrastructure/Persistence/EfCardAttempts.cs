using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// Each try is one update that the database itself decides: of two calls that come together for the same order, only one
/// finds the order as it read it, and only that one goes on to charge the card.
/// </summary>
public sealed class EfCardAttempts(PlatformDbContext db, TimeProvider clock) : ICardAttempts
{
    public async Task<bool> BeginAsync(Guid orderId, string? last, PaymentCharge attempt, int most, CancellationToken cancellationToken) =>
        await db.SiteOrders
            .Where(item => item.Id == orderId && item.Status == (int)SiteOrderStatus.Pending && item.ChargeId == last && item.CardAttempts < most)
            .ExecuteUpdateAsync(set => set
                .SetProperty(item => item.Method, (int)PaymentMethod.Card)
                .SetProperty(item => item.ChargeId, attempt.Id)
                .SetProperty(item => item.ChargePageUrl, (string?)null)
                .SetProperty(item => item.BoletoUrl, (string?)null)
                .SetProperty(item => item.PixCode, (string?)null)
                .SetProperty(item => item.BoletoLine, (string?)null)
                .SetProperty(item => item.BoletoDueOn, (DateOnly?)null)
                .SetProperty(item => item.ChargeUntil, attempt.Until)
                .SetProperty(item => item.CardAttempts, item => item.CardAttempts + 1), cancellationToken) == 1;

    public Task EndAsync(Guid orderId, string chargeId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // only the card's: a Pix asked at the same moment may have taken the id first, and it is still to be paid
        return db.SiteOrders
            .Where(item => item.Id == orderId && item.Status == (int)SiteOrderStatus.Pending && item.ChargeId == chargeId && item.Method == (int)PaymentMethod.Card)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.ChargeUntil, now), cancellationToken);
    }
}
