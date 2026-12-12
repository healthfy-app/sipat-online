using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The paid orders whose e-mails did not leave yet. The database is the queue, so a restart loses none, and each order is
/// taken by moving its next try ahead: two servers never send the same one at the same time.
/// </summary>
public sealed class SiteOrderMailbox(PlatformDbContext db, ISiteOrderStore orders, TimeProvider clock)
{
    private const int Batch = 20;

    public async Task<IReadOnlyList<SiteOrder>> TakeDueAsync(TimeSpan retryAfter, int attempts, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var due = await db.SiteOrders.Where(item => item.MailDueAt <= now && item.MailAttempts < attempts)
            .OrderBy(item => item.MailDueAt).Select(item => item.Id).Take(Batch).ToListAsync(cancellationToken);
        var taken = new List<SiteOrder>();
        foreach (var id in due)
        {
            var mine = await db.SiteOrders.Where(item => item.Id == id && item.MailDueAt <= now).ExecuteUpdateAsync(set => set
                .SetProperty(item => item.MailDueAt, now + retryAfter)
                .SetProperty(item => item.MailAttempts, item => item.MailAttempts + 1), cancellationToken) == 1;
            if (mine && await orders.FindAsync(id, cancellationToken) is { } order) taken.Add(order);
        }

        return taken;
    }

    public Task DoneAsync(Guid id, CancellationToken cancellationToken) =>
        db.SiteOrders.Where(item => item.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.MailDueAt, (DateTimeOffset?)null), cancellationToken);
}
