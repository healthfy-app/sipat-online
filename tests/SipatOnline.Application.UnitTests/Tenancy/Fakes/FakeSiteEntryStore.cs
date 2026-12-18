using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The entries of the orders kept by the other store, with the same conditions of the real one.</summary>
internal sealed class FakeSiteEntryStore(FakeSiteOrderStore orders) : ISiteEntryStore
{
    public Task<IReadOnlyList<SiteOrder>> LatestAsync(int take, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SiteOrder>>(
        [.. orders.All.Where(order => order.Entry != EntryStatus.None).OrderByDescending(order => order.CreatedAt).Take(take)]);

    public Task<int> CountWaitingAsync(CancellationToken cancellationToken) => Task.FromResult(orders.All.Count(order =>
        order is { Entry: EntryStatus.Waiting, CompanyId: not null, Status: not SiteOrderStatus.Refunded } || order.IsPaidAfterBlocked));

    public Task<SiteOrder?> OfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(orders.All.FirstOrDefault(order => order.CompanyId == companyId && !order.IsRenewal && order.Entry != EntryStatus.None));

    /// <summary>What happens between an order being read and its entry being moved, once: the other operator.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public async Task<SiteOrder?> MoveAsync(Guid id, EntryStatus from, EntryStatus to, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await OtherAsync();
        if (await orders.FindAsync(id, cancellationToken) is not { } order || order.Entry != from) return null;
        await orders.Change(id, row => row with { Entry = to, EntryAt = at });
        return await orders.FindAsync(id, cancellationToken);
    }

    public async Task<bool> SayPaymentAsync(Guid id, SiteOrderStatus seen, OrderPaymentStatus payment, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await OtherAsync();
        if (await orders.FindAsync(id, cancellationToken) is not { } order || order.Status != seen) return false;
        if (payment == OrderPaymentStatus.Pending && !order.PaidByHand) return false;
        await orders.Change(id, row => payment switch
        {
            OrderPaymentStatus.Paid => row with
            {
                Status = row.CompanyId is null ? SiteOrderStatus.Paid : SiteOrderStatus.Active,
                PaidByHand = row.PaidByHand || row.PaidAt is null,
                PaidAt = row.PaidAt ?? at,
            },
            OrderPaymentStatus.Refunded => row with { Status = SiteOrderStatus.Refunded },
            _ => row with { Status = SiteOrderStatus.Pending, PaidByHand = false, PaidAt = null },
        });
        return true;
    }

    private async Task OtherAsync()
    {
        if (Meanwhile is not { } other) return;
        Meanwhile = null;
        await other();
    }
}
